using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// Turns menu artwork plus compiled button commands into an IG display set: one shared palette (id 0) for all
    /// pages, three objects per button (normal, selected, activated) with consecutive ids, one button per BOG.
    /// </summary>
    public static class MenuGraphicsBuilder
    {
        /// <summary>Builds the display set.</summary>
        /// <param name="artwork">Pages and buttons.</param>
        /// <param name="commands">Commands for every button id (from <see cref="NavigationCompiler"/>).</param>
        /// <exception cref="ArgumentException">A button has no commands, or state images differ in size.</exception>
        public static MenuGraphics Build(MenuArtwork artwork, IReadOnlyDictionary<ushort, IReadOnlyList<HdmvCommand>> commands)
        {
            ArgumentNullException.ThrowIfNull(artwork);
            ArgumentNullException.ThrowIfNull(commands);
            bool hd = artwork.Height > 576;

            // One object per distinct image instance: a state image shared by several buttons (or by two states of
            // one button) is coded once, which keeps the IG display set small.
            List<RgbaImage> images = [];
            Dictionary<RgbaImage, ushort> objectOf = new(ReferenceEqualityComparer.Instance);
            ushort ObjectFor(RgbaImage image)
            {
                if (!objectOf.TryGetValue(image, out ushort id))
                {
                    id = (ushort)images.Count;
                    objectOf[image] = id;
                    images.Add(image);
                }

                return id;
            }

            foreach (ButtonArtwork button in artwork.Pages.SelectMany(p => p.Buttons))
            {
                if (button.Selected.Width != button.Normal.Width || button.Activated.Width != button.Normal.Width
                    || button.Selected.Height != button.Normal.Height || button.Activated.Height != button.Normal.Height)
                {
                    throw new ArgumentException($"Button {button.ButtonId}: all three state images must be the same size.", nameof(artwork));
                }

                ObjectFor(button.Normal);
                ObjectFor(button.Selected);
                ObjectFor(button.Activated);
            }

            QuantizedGraphics quantized = PaletteQuantizer.Quantize(images, paletteId: 0, hd);
            List<IgObject> objects = quantized.Images.Select((image, i) => new IgObject((ushort)i, image)).ToList();

            List<IgPage> pages = [];
            foreach (PageArtwork page in artwork.Pages)
            {
                List<(int? Key, List<ButtonArtwork> Members)> grouped = [];
                foreach (ButtonArtwork button in page.Buttons)
                {
                    int index = button.GroupId is int key ? grouped.FindIndex(g => g.Key == key) : -1;
                    if (index < 0)
                    {
                        grouped.Add((button.GroupId, [button]));
                    }
                    else
                    {
                        grouped[index].Members.Add(button);
                    }
                }

                List<ButtonOverlapGroup> groups = [];
                foreach ((int? _, List<ButtonArtwork> members) in grouped)
                {
                    List<IgButton> igButtons = [];
                    foreach (ButtonArtwork button in members)
                    {
                        if (!commands.TryGetValue(button.ButtonId, out IReadOnlyList<HdmvCommand>? buttonCommands))
                        {
                            throw new ArgumentException($"No commands were compiled for button {button.ButtonId}.", nameof(commands));
                        }

                        igButtons.Add(new IgButton(
                            button.ButtonId, button.X, button.Y, button.Up, button.Down, button.Left, button.Right,
                            ButtonStateObjects.Static(objectOf[button.Normal]),
                            ButtonStateObjects.Static(objectOf[button.Selected]),
                            ButtonStateObjects.Static(objectOf[button.Activated]),
                            buttonCommands,
                            button.SelectedSoundId,
                            button.ActivatedSoundId,
                            AutoAction: button.AutoAction));
                    }

                    ushort defaultValid = (members.FirstOrDefault(b => b.GroupDefault) ?? members[0]).ButtonId;
                    groups.Add(new ButtonOverlapGroup(defaultValid, igButtons));
                }

                pages.Add(new IgPage(page.PageId, 0, groups, page.DefaultSelectedButtonId, 0xFFFF, page.UoMask));
            }

            InteractiveComposition composition = new(artwork.Width, artwork.Height, artwork.FrameRate, pages, artwork.UiModel);
            IgDisplaySet displaySet = new(composition, [quantized.Palette], objects);
            IReadOnlyList<string> errors = IgCompositionValidator.Validate(displaySet);
            if (errors.Count > 0)
            {
                throw new ArgumentException("Menu artwork is invalid: " + string.Join(" ", errors), nameof(artwork));
            }

            return new MenuGraphics(displaySet, quantized.IsExact, quantized.Images);
        }
    }
}
