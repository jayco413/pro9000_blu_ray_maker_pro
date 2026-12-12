using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Tests.Graphics
{
    /// <summary>Overlap groups with several buttons and shared state images.</summary>
    public sealed class MenuGraphicsBuilderTests
    {
        private static RgbaImage Solid(int width, int height, byte r, byte g, byte b, byte a = 255)
        {
            byte[] pixels = new byte[width * height * 4];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = r;
                pixels[i + 1] = g;
                pixels[i + 2] = b;
                pixels[i + 3] = a;
            }

            return new RgbaImage(width, height, pixels);
        }

        private static ButtonArtwork Button(ushort id, ushort x, ushort y, RgbaImage n, RgbaImage s, RgbaImage a, int? group = null, bool groupDefault = false)
            => new(id, x, y, n, s, a, id, id, id, id, GroupId: group, GroupDefault: groupDefault);

        [Fact]
        public void GroupsButtonsAndSharesImageObjects()
        {
            RgbaImage off = Solid(20, 20, 200, 200, 200);
            RgbaImage on = Solid(20, 20, 230, 180, 70);
            RgbaImage normal = Solid(100, 30, 240, 240, 240);
            RgbaImage selected = Solid(100, 30, 230, 180, 70);
            MenuArtwork artwork = new(1920, 1080, FrameRate.Rate2997,
            [
                new PageArtwork(0,
                [
                    Button(1, 200, 200, off, off, off, group: 7, groupDefault: true),
                    Button(2, 200, 200, on, on, on, group: 7),
                    Button(3, 240, 195, normal, selected, selected),
                    Button(4, 200, 300, off, off, off, group: 8, groupDefault: true),
                    Button(5, 200, 300, on, on, on, group: 8),
                ]),
            ]);
            Dictionary<ushort, IReadOnlyList<HdmvCommand>> commands = new()
            {
                [1] = [], [2] = [], [3] = [HdmvCommands.Move(6, 1)], [4] = [], [5] = [],
            };

            MenuGraphics graphics = MenuGraphicsBuilder.Build(artwork, commands);
            IgPage page = graphics.DisplaySet.Composition.Pages[0];

            Assert.Equal(3, page.BogGroups.Count);
            Assert.Equal(new ushort[] { 1, 2 }, page.BogGroups[0].Buttons.Select(b => b.Id));
            Assert.Equal(1, page.BogGroups[0].DefaultValidButtonId);
            Assert.Equal(new ushort[] { 3 }, page.BogGroups[1].Buttons.Select(b => b.Id));
            Assert.Equal(new ushort[] { 4, 5 }, page.BogGroups[2].Buttons.Select(b => b.Id));

            // Four distinct images: off, on, normal, selected; buttons 1 and 4 share the "off" object.
            Assert.Equal(4, graphics.DisplaySet.Objects.Count);
            IgButton first = page.BogGroups[0].Buttons[0];
            IgButton other = page.BogGroups[2].Buttons[0];
            Assert.Equal(first.Normal, other.Normal);
            Assert.Equal(first.Normal, first.Selected);
            IgButton text = page.BogGroups[1].Buttons[0];
            Assert.Equal(text.Selected, text.Activated);
            Assert.NotEqual(text.Normal, text.Selected);
        }

        [Fact]
        public void UngroupedButtonsKeepOneGroupEach()
        {
            RgbaImage image = Solid(10, 10, 255, 255, 255);
            MenuArtwork artwork = new(1920, 1080, FrameRate.Rate2997,
                [new PageArtwork(0, [Button(1, 100, 100, image, image, image), Button(2, 100, 200, image, image, image)])]);

            MenuGraphics graphics = MenuGraphicsBuilder.Build(artwork, new Dictionary<ushort, IReadOnlyList<HdmvCommand>> { [1] = [], [2] = [] });

            Assert.Equal(2, graphics.DisplaySet.Composition.Pages[0].BogGroups.Count);
            Assert.Single(graphics.DisplaySet.Objects);
        }
    }
}
