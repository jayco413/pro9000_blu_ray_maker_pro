using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Tests.Graphics
{
    /// <summary>The in-film menu IG (ADR-0004): hidden Idle with real objects, arrow-revealed Menu hint, no time-outs.</summary>
    public sealed class InFilmMenuGraphicsTests
    {
        private static RgbaImage Hint()
        {
            byte[] pixels = new byte[120 * 40 * 4];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = i % 16 == 0 ? ((byte)237, (byte)230, (byte)214, (byte)255) : ((byte)12, (byte)10, (byte)8, (byte)200);
            }

            return new RgbaImage(120, 40, pixels);
        }

        private static IgDisplaySet Build() => InFilmMenuGraphics.Build(
            new InFilmMenuArtwork(1920, 1080, FrameRate.Rate2997, Hint(), 1700, 54, 4001, 4002),
            NavigationCompiler.ReturnToMenuCommands());

        [Fact]
        public void OnePageWithIdleFirstAndNoDefaultSoPsr10Survives()
        {
            IgDisplaySet set = Build();

            IgPage page = Assert.Single(set.Composition.Pages);
            Assert.Equal(0, page.Id);
            Assert.Equal(0xFFFF, page.DefaultSelectedButtonId);
            Assert.Equal(UoMask.None, page.UoMask);
            Assert.Equal(IgUserInterfaceModel.AlwaysOn, set.Composition.UiModel);
            Assert.Equal(CompositionState.EpochStart, set.Composition.State);
            Assert.Equal(0UL, set.Composition.SelectionTimeOutPts);
            Assert.Equal(0UL, set.Composition.CompositionTimeOutPts);
            Assert.Equal(0U, set.Composition.UserTimeOutDuration);
            Assert.Equal(4001, page.BogGroups[0].Buttons[0].Id);
            Assert.Equal(4002, page.BogGroups[1].Buttons[0].Id);
        }

        [Fact]
        public void IdleIsInvisibleButDrawnAndDoesNothing()
        {
            IgDisplaySet set = Build();
            IgButton idle = set.Composition.Pages[0].BogGroups[0].Buttons[0];
            Palette palette = set.Palettes[0];

            foreach (ButtonStateObjects state in new[] { idle.Normal, idle.Selected, idle.Activated })
            {
                Assert.NotEqual(0xFFFF, state.StartObjectId); // a real object: libbluray needs one drawn to take keys
                IgObject obj = set.Objects.Single(o => o.Id == state.StartObjectId);
                Assert.Equal(InFilmMenuGraphics.IdleSize, obj.Image.Width);
                Assert.All(obj.Image.Indices, i => Assert.Equal(0, palette.Entries[i].T));
            }

            Assert.Empty(idle.Commands);
            Assert.Equal(new[] { 4002, 4002, 4002, 4002 }, new int[] { idle.UpButtonId, idle.DownButtonId, idle.LeftButtonId, idle.RightButtonId });
            Assert.Equal(1700 + 120 - 8, idle.X);
        }

        [Fact]
        public void MenuShowsTheHintOnlyWhenSelectedAndReturnsLikeTheTitleEnd()
        {
            IgDisplaySet set = Build();
            IgButton menu = set.Composition.Pages[0].BogGroups[1].Buttons[0];
            Palette palette = set.Palettes[0];
            IgObject normal = set.Objects.Single(o => o.Id == menu.Normal.StartObjectId);
            IgObject selected = set.Objects.Single(o => o.Id == menu.Selected.StartObjectId);

            Assert.All(normal.Image.Indices, i => Assert.Equal(0, palette.Entries[i].T));
            Assert.Contains(selected.Image.Indices, i => palette.Entries[i].T == 255);
            Assert.Equal(menu.Selected, menu.Activated);
            Assert.Equal((120, 40), (normal.Image.Width, normal.Image.Height));
            Assert.Equal(NavigationCompiler.ReturnToMenuCommands(), menu.Commands);
            Assert.Equal(new[] { 4001, 4001, 4001, 4001 }, new int[] { menu.UpButtonId, menu.DownButtonId, menu.LeftButtonId, menu.RightButtonId });
            Assert.Equal((1700, 54), (menu.X, menu.Y));
        }

        [Fact]
        public void AcquisitionPointRepeatsTheCompositionUnchanged()
        {
            IgDisplaySet set = Build();

            IgDisplaySet repeat = InFilmMenuGraphics.AsAcquisitionPoint(set);

            Assert.Equal(CompositionState.AcquisitionPoint, repeat.Composition.State);
            Assert.Equal(set.Composition.CompositionNumber, repeat.Composition.CompositionNumber);
            Assert.Same(set.Composition.Pages, repeat.Composition.Pages);
            Assert.Same(set.Objects, repeat.Objects);
        }

        [Fact]
        public void DisplaySetIsSmall()
        {
            int bytes = IgDisplaySetEncoder.Encode(Build(), 54_000_000, IgDecoderModel.Conservative).Sum(s => s.Bytes.Length);

            Assert.InRange(bytes, 100, 16_000);
        }

        [Theory]
        [InlineData(VideoFormat.Format480i, 720, 480)]
        [InlineData(VideoFormat.Format576i, 720, 576)]
        [InlineData(VideoFormat.Format720p, 1280, 720)]
        [InlineData(VideoFormat.Format1080i, 1920, 1080)]
        [InlineData(VideoFormat.Format1080p, 1920, 1080)]
        public void PlaneFollowsTheVideoFormat(VideoFormat format, int width, int height)
        {
            Assert.Equal(((ushort)width, (ushort)height), InFilmMenuGraphics.PlaneFor(format));
        }

        [Fact]
        public void RejectsAHintOffThePlaneAndClashingIds()
        {
            Assert.Throws<ArgumentException>(() => InFilmMenuGraphics.Build(
                new InFilmMenuArtwork(720, 480, FrameRate.Rate2997, Hint(), 650, 24, 4001, 4002), []));
            Assert.Throws<ArgumentException>(() => InFilmMenuGraphics.Build(
                new InFilmMenuArtwork(720, 480, FrameRate.Rate2997, Hint(), 100, 24, 4001, 4001), []));
        }
    }
}
