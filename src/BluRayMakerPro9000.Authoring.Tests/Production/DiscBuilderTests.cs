using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Production;

namespace BluRayMakerPro9000.Authoring.Tests.Production
{
    /// <summary>Plan parsing, plan-to-navigation mapping and chapter snapping of the production disc builder.</summary>
    public sealed class DiscBuilderTests
    {
        private static AuthoringPlan SamplePlan()
        {
            PlanButton Button(int id, PlanAction action, int? group = null, bool auto = false) =>
                new(id, $"b{id}", 100, 100 + id, 10, 10, "img/a.rgba", "img/a.rgba", "img/a.rgba", id, id, id, id, action, group, AutoAction: auto);
            return new AuthoringPlan(
                AuthoringPlan.FormatName,
                1,
                "Disc",
                "VOLUME",
                0,
                [
                    new PlanTitle("film", "Film", "film", 2, 5, [new PlanChapter(1, 0, "A"), new PlanChapter(2, 10, "B")]),
                    new PlanTitle("x-extra", "Extra", "x-extra", 1, 0, [new PlanChapter(1, 0, "Start")]),
                ],
                [
                    new PlanMenu("main", "m.264", "m.ac3", false,
                        [new PlanPage(0, 0xFFFF, [Button(1, new PlanAction("showMenu", Menu: 1))])]),
                    new PlanMenu("film-film", "f.264", "f.ac3", false,
                    [
                        new PlanPage(0, 0xFFFF,
                        [
                            Button(201, new PlanAction("playTitle", Title: 1)),
                            Button(202, new PlanAction("showPage", Page: 1, Button: 213)),
                            Button(203, new PlanAction("playChapter", Title: 1, Chapter: 2)),
                            Button(204, new PlanAction("showMenu", Menu: 0, Button: 1)),
                        ]),
                        new PlanPage(1, 212,
                        [
                            Button(210, new PlanAction("none"), group: 1),
                            Button(211, new PlanAction("none"), group: 1),
                            Button(212, new PlanAction("selectOption", Register: 6, Value: 0, On: 211, Off: [])),
                            Button(213, new PlanAction("syncOptions", Options: [new PlanOption(6, 0, 211, 212)], Fallback: 212), auto: true),
                            Button(214, new PlanAction("playTitle", Title: 2)),
                        ]),
                    ]),
                ]);
        }

        [Fact]
        public void PlanRoundTripsThroughJson()
        {
            AuthoringPlan plan = SamplePlan();

            AuthoringPlan parsed = AuthoringPlan.Parse(plan.ToJson());

            Assert.Equal(plan.ToJson(), parsed.ToJson());
            Assert.Equal(5, parsed.Titles[0].SubtitleStreams);
            Assert.Equal(212, parsed.Menus[1].Pages[1].Buttons[3].Action.Options![0].Focus);
        }

        [Fact]
        public void RejectsOtherFormatsAndUnknownFields()
        {
            Assert.Throws<InvalidDataException>(() => AuthoringPlan.Parse(SamplePlan().ToJson().Replace(AuthoringPlan.FormatName, "x", StringComparison.Ordinal)));
            Assert.ThrowsAny<System.Text.Json.JsonException>(() => AuthoringPlan.Parse(SamplePlan().ToJson().Replace("\"discTitle\"", "\"surprise\":1,\"discTitle\"", StringComparison.Ordinal)));
        }

        [Fact]
        public void MapsThePlanToNavigation()
        {
            DiscNavigation navigation = DiscBuilder.ToNavigation(SamplePlan());

            Assert.Equal(new ushort[] { 1, 2 }, navigation.Titles.Select(t => t.PlaylistNumber));
            Assert.Equal(new TitleStreamSelection(2, 5), navigation.Titles[0].Streams);
            Assert.Equal(new[] { 0, 1 }, navigation.Titles[0].ChapterMarkIndexes);
            Assert.Equal(new ushort[] { 100, 101 }, navigation.Menus.Select(m => m.PlaylistNumber));
            MenuPageDefinition options = navigation.Menus[1].Pages[1];
            Assert.IsType<NoAction>(options.Buttons[0].Action);
            SelectOptionAction select = Assert.IsType<SelectOptionAction>(options.Buttons[2].Action);
            Assert.Equal((6, 0u, (ushort)211), (select.Register, select.Value, select.OnIndicator));
            Assert.Empty(select.OffIndicators);
            SyncOptionsAction sync = Assert.IsType<SyncOptionsAction>(options.Buttons[3].Action);
            Assert.Equal(new OptionState(6, 0, 211, 212), sync.Options[0]);
            Assert.Equal(new ShowPageAction(1, 213), navigation.Menus[1].Pages[0].Buttons[1].Action);

            CompiledNavigation compiled = NavigationCompiler.Compile(navigation);
            Assert.Equal(2, compiled.TitleObjectIds.Count);
        }

        [Fact]
        public void UnknownActionIsRejected()
        {
            AuthoringPlan plan = SamplePlan();
            AuthoringPlan broken = plan with
            {
                Menus = [plan.Menus[0] with { Pages = [new PlanPage(0, 0xFFFF, [plan.Menus[0].Pages[0].Buttons[0] with { Action = new PlanAction("dance") }])] }, plan.Menus[1]],
            };

            Assert.Throws<InvalidDataException>(() => DiscBuilder.ToNavigation(broken));
        }

        private static ClipInfo Clip()
        {
            // 29.97 fps, an IDR every 15 frames (0.5005 s): PTS step 45045 at 90 kHz from PTS 54000 (0.6 s).
            List<EpMapEntry> entries = Enumerable.Range(0, 200).Select(i => new EpMapEntry(54000UL + ((ulong)i * 45045), (uint)(i * 100), 1)).ToList();
            return new ClipInfo(20000, 27000, 27000 + (200 * 45045 / 2), [], 0x1011, entries);
        }

        [Fact]
        public void SnapsChaptersToTheNearestIdr()
        {
            IReadOnlyList<uint> marks = DiscBuilder.SnapChapters(
                [new PlanChapter(1, 0, "a"), new PlanChapter(2, 10.0, "b"), new PlanChapter(3, 20.3, "c")], Clip(), out double worst);

            Assert.Equal(27000u, marks[0]);
            // 10.0 s -> 900000 ticks after the start: entries 19 (855855) and 20 (900900): 20 is nearer.
            Assert.Equal((uint)((54000 + (20 * 45045)) / 2), marks[1]);
            // 20.3 s -> 1827000: entries 40 (1801800) and 41 (1846845): 41 is 19845 away, 40 is 25200 away.
            Assert.Equal((uint)((54000 + (41 * 45045)) / 2), marks[2]);
            Assert.InRange(worst, 0.2, 0.23);
        }

        [Fact]
        public void BudgetFlagsTooManyButtonsAndCodedBytes()
        {
            byte[] pixels = new byte[4 * 4 * 4];
            Array.Fill(pixels, (byte)255);
            RgbaImage image = new(4, 4, pixels);
            List<ButtonArtwork> buttons = Enumerable.Range(1, 33)
                .Select(i => new ButtonArtwork((ushort)i, 100, (ushort)(100 + (i * 10)), image, image, image, (ushort)i, (ushort)i, (ushort)i, (ushort)i))
                .ToList();
            Dictionary<ushort, IReadOnlyList<HdmvCommand>> commands = buttons.ToDictionary(b => b.ButtonId, _ => (IReadOnlyList<HdmvCommand>)[]);
            MenuGraphics graphics = MenuGraphicsBuilder.Build(
                new MenuArtwork(1920, 1080, FrameRate.Rate2997, [new PageArtwork(0, buttons)]), commands);

            IReadOnlyList<string> problems = DiscBuilder.CheckBudget(graphics.DisplaySet, 2 << 20);

            Assert.Equal(2, problems.Count);
            Assert.Contains("33 buttons", problems[0], StringComparison.Ordinal);
            Assert.Contains("coded bytes", problems[1], StringComparison.Ordinal);
            Assert.Empty(DiscBuilder.CheckBudget(graphics.DisplaySet with
            {
                Composition = graphics.DisplaySet.Composition with { Pages = [graphics.DisplaySet.Composition.Pages[0] with { BogGroups = [.. graphics.DisplaySet.Composition.Pages[0].BogGroups.Take(32)] }] },
            }, 1000));
        }

        [Theory]
        [InlineData(1.0, 0.0)]   // chapter 1 not at 0
        [InlineData(0.0, 0.1)]   // chapter 2 snaps onto chapter 1's IDR
        [InlineData(0.0, 500.0)] // past the end
        public void RejectsBadChapters(double first, double second)
        {
            Assert.Throws<InvalidDataException>(() => DiscBuilder.SnapChapters(
                [new PlanChapter(1, first, "a"), new PlanChapter(2, second, "b")], Clip(), out _));
        }

        private static PlanInFilmMenu InFilm(int idle = 4001, int menu = 4002) => new(idle, menu, 5.0,
        [
            new PlanHint(1920, 1080, "16:9", "img/h1080.rgba", 200, 60, 1624, 54),
            new PlanHint(720, 480, "4:3", "img/h480a.rgba", 100, 30, 584, 24),
            new PlanHint(720, 480, "16:9", "img/h480w.rgba", 80, 30, 604, 24),
        ]);

        [Fact]
        public void InFilmMenuRoundTripsAndPreselectsIdleInEveryTitle()
        {
            AuthoringPlan plan = SamplePlan() with { InFilmMenu = InFilm() };

            AuthoringPlan parsed = AuthoringPlan.Parse(plan.ToJson());
            DiscNavigation navigation = DiscBuilder.ToNavigation(parsed);

            Assert.Equal(plan.ToJson(), parsed.ToJson());
            Assert.Equal(3, parsed.InFilmMenu!.Hints.Count);
            Assert.All(navigation.Titles, t => Assert.Equal((ushort)4001, t.InFilmIdleButton));
            Assert.Null(AuthoringPlan.Parse(SamplePlan().ToJson()).InFilmMenu);
            Assert.All(DiscBuilder.ToNavigation(SamplePlan()).Titles, t => Assert.Null(t.InFilmIdleButton));
        }

        [Fact]
        public void InFilmButtonsMustNotReuseMenuButtonIds()
        {
            Assert.Throws<InvalidDataException>(() => DiscBuilder.ToNavigation(SamplePlan() with { InFilmMenu = InFilm(menu: 201) }));
            Assert.Throws<InvalidDataException>(() => DiscBuilder.ToNavigation(SamplePlan() with { InFilmMenu = InFilm(4001, 4001) }));
            Assert.Throws<ArgumentException>(() => NavigationCompiler.Compile(DiscBuilder.ToNavigation(SamplePlan() with { InFilmMenu = InFilm(idle: 202) })));
        }

        [Fact]
        public void HintIsPickedByPlaneAndAspect()
        {
            PlanInFilmMenu settings = InFilm();

            Assert.Equal("img/h480a.rgba", InFilmMenuInjector.HintFor(settings, StreamAttributes.H264Video(VideoFormat.Format480i, FrameRate.Rate2997, AspectRatio.Ratio4By3)).Image);
            Assert.Equal("img/h480w.rgba", InFilmMenuInjector.HintFor(settings, StreamAttributes.H264Video(VideoFormat.Format480i, FrameRate.Rate2997, AspectRatio.Ratio16By9)).Image);
            Assert.Equal("img/h1080.rgba", InFilmMenuInjector.HintFor(settings, StreamAttributes.H264Video(VideoFormat.Format1080i, FrameRate.Rate2997)).Image);
            Assert.Throws<InvalidDataException>(() => InFilmMenuInjector.HintFor(settings, StreamAttributes.H264Video(VideoFormat.Format720p, FrameRate.Rate5994)));
        }
    }
}
