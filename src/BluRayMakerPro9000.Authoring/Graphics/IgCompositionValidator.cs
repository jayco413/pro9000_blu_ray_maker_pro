using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// Checks a display set against the rules libbluray hard-fails on and the conservative limits we author to
    /// (interactive-graphics.md sections 6 and 8).
    /// </summary>
    public static class IgCompositionValidator
    {
        /// <summary>Returns every problem found; an empty list means the display set is valid.</summary>
        public static IReadOnlyList<string> Validate(IgDisplaySet displaySet)
        {
            ArgumentNullException.ThrowIfNull(displaySet);
            List<string> errors = [];
            InteractiveComposition composition = displaySet.Composition;
            HashSet<byte> paletteIds = displaySet.Palettes.Select(p => p.Id).ToHashSet();
            Dictionary<ushort, IgObject> objects = [];
            foreach (IgObject graphicsObject in displaySet.Objects)
            {
                if (!objects.TryAdd(graphicsObject.Id, graphicsObject))
                {
                    errors.Add($"Object id {graphicsObject.Id} is defined twice.");
                }
            }

            if (composition.Pages.All(p => p.Id != 0))
            {
                errors.Add("Page 0 is missing; menus always start on page 0.");
            }

            if (composition.Pages.Select(p => p.Id).Distinct().Count() != composition.Pages.Count)
            {
                errors.Add("Page ids are not unique.");
            }

            if (composition.Pages.Any(p => p.Id == 0xFF))
            {
                errors.Add("Page id 0xFF is reserved.");
            }

            HashSet<ushort> allButtonIds = [];
            foreach (IgPage page in composition.Pages)
            {
                if (!paletteIds.Contains(page.PaletteId))
                {
                    errors.Add($"Page {page.Id} references palette {page.PaletteId}, which is not delivered.");
                }

                List<IgButton> buttons = page.BogGroups.SelectMany(b => b.Buttons).ToList();
                HashSet<ushort> pageIds = buttons.Select(b => b.Id).ToHashSet();
                foreach (IgButton button in buttons)
                {
                    if (!allButtonIds.Add(button.Id))
                    {
                        errors.Add($"Button id {button.Id} is not unique within the ICS.");
                    }

                    foreach (ushort neighbour in new[] { button.UpButtonId, button.DownButtonId, button.LeftButtonId, button.RightButtonId })
                    {
                        if (!pageIds.Contains(neighbour))
                        {
                            errors.Add($"Button {button.Id} on page {page.Id} has neighbour {neighbour}, which is not on that page.");
                        }
                    }

                    foreach (ButtonStateObjects state in new[] { button.Normal, button.Selected, button.Activated })
                    {
                        CheckObjects(errors, objects, button, state, composition);
                    }

                    if (button.Commands.Any(IsPlayPlaylist))
                    {
                        errors.Add($"Button {button.Id} uses PlayPL; libbluray rejects it in button commands (hdmv_vm.c:647-652).");
                    }
                }

                if (page.DefaultSelectedButtonId != 0xFFFF && !pageIds.Contains(page.DefaultSelectedButtonId))
                {
                    errors.Add($"Page {page.Id} default selected button {page.DefaultSelectedButtonId} is not on the page.");
                }

                foreach (ButtonOverlapGroup bog in page.BogGroups)
                {
                    if (bog.DefaultValidButtonId != 0xFFFF && bog.Buttons.All(b => b.Id != bog.DefaultValidButtonId))
                    {
                        errors.Add($"A BOG on page {page.Id} has default valid button {bog.DefaultValidButtonId}, which is not in the group.");
                    }
                }
            }

            return errors;
        }

        private static void CheckObjects(
            List<string> errors, Dictionary<ushort, IgObject> objects, IgButton button, ButtonStateObjects state,
            InteractiveComposition composition)
        {
            if (state.StartObjectId == 0xFFFF && state.EndObjectId == 0xFFFF)
            {
                return;
            }

            if (state.EndObjectId < state.StartObjectId)
            {
                errors.Add($"Button {button.Id} has an object range {state.StartObjectId}..{state.EndObjectId} that runs backwards.");
                return;
            }

            for (int id = state.StartObjectId; id <= state.EndObjectId; id++)
            {
                if (!objects.TryGetValue((ushort)id, out IgObject? graphicsObject))
                {
                    errors.Add($"Button {button.Id} references object {id}, which is not delivered.");
                    continue;
                }

                if (button.X + graphicsObject.Image.Width > composition.Width || button.Y + graphicsObject.Image.Height > composition.Height)
                {
                    errors.Add($"Button {button.Id} object {id} extends past the {composition.Width}x{composition.Height} plane.");
                }
            }
        }

        private static bool IsPlayPlaylist(HdmvCommand command)
        {
            // BRANCH group, PLAY sub-group, options 0-2 (PlayPL, PlayPLatPI, PlayPLatMK).
            return command.Group == 0 && command.SubGroup == 2 && command.BranchOption <= 2;
        }
    }
}
