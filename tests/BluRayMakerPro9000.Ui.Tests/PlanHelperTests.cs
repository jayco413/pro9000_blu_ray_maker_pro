using Avalonia.Headless.XUnit;
using BluRayMakerPro9000.AppSupport.Safety;
using BluRayMakerPro9000.Authoring.Simulation;
using BluRayMakerPro9000.Windows.Plan;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>The small helpers of the plan windows: output-folder rules, the clips-folder finder and the preview text.</summary>
    public sealed class PlanHelperTests
    {
        private static readonly string Root = Path.Combine(Path.GetTempPath(), "BluRayMakerPro9000.Ui.Tests", "rules");

        [AvaloniaFact]
        public void OutputsUnderAReadOnlyRootAreRefused()
        {
            ReadOnlyRootGuard guard = new([Path.Combine(Root, "media")]);

            string? refusal = OutputFolderRules.Check(Path.Combine(Root, "media", "disc"), guard);

            Assert.NotNull(refusal);
            Assert.Contains("read-only media root", refusal, StringComparison.Ordinal);
            Assert.Null(OutputFolderRules.Check(Path.Combine(Root, "media2", "disc"), guard));
        }

        [AvaloniaFact]
        public void OutputsOnInsideOrAroundASourceAreRefused()
        {
            string clips = Path.Combine(Root, "work", "clips");

            Assert.Contains("is the source folder", OutputFolderRules.Check(clips, null, clips), StringComparison.Ordinal);
            Assert.Contains("is the source folder", OutputFolderRules.Check(Path.Combine(clips, "film_bd"), null, clips), StringComparison.Ordinal);
            Assert.Contains("contains the source folder", OutputFolderRules.Check(Path.Combine(Root, "work"), null, clips), StringComparison.Ordinal);
            Assert.Null(OutputFolderRules.Check(Path.Combine(Root, "work", "clips-ig"), null, clips, null));
            Assert.Equal("Choose an output folder first.", OutputFolderRules.Check(null, null, clips));
        }

        [AvaloniaFact]
        public void TheClipsFolderIsFoundByNameOrByTheFirstClip()
        {
            using PlanTestFiles files = new();
            Assert.Null(ClipsFolderFinder.Find(files.Plan, files.PlanDirectory));

            string mux = files.CreateClips("mux", 10);
            Assert.Equal(mux, ClipsFolderFinder.Find(files.Plan, files.PlanDirectory));

            string clips = Path.Combine(files.Root, "clips");
            Directory.CreateDirectory(clips);
            Assert.Equal(clips, ClipsFolderFinder.Find(files.Plan, files.PlanDirectory));
        }

        [AvaloniaFact]
        public void StepsAreLoggedWithTheirEventsOrWhyNothingHappened()
        {
            NavigatorSnapshot state = new(PlayerMode.Menu, 0, "main", 0, 1, null, null);
            NavigationStep moved = new("Press Down", [new NavigationEvent(NavigationEventKind.ButtonSelected, "Button 2 (b) is selected on page 0.", 2)], state, null);
            NavigationStep nothing = new("Press Back", [], state, "HDMV discs never receive the Back key.");

            Assert.Equal(["Press Down", "    Button 2 (b) is selected on page 0."], PreviewText.StepLines(moved));
            Assert.Equal(["Press Back", "    nothing happened: HDMV discs never receive the Back key."], PreviewText.StepLines(nothing));
            Assert.Equal(
                "Playing title 3: Harbor Lights, chapter 4, audio 2, subtitles off",
                PreviewText.PlayingCard(new PlaybackState(3, "harbor-lights", "Harbor Lights", 4, 2, null, 4001, false)));
            Assert.Equal(
                "Playing title 1: Film, chapter 1, audio none, subtitles 2",
                PreviewText.PlayingCard(new PlaybackState(1, "film", "Film", 1, null, 2, null, false)));
        }

        [AvaloniaFact]
        public void TheStateSummaryNamesTheMenuPageButtonAndRegisters()
        {
            using PlanTestFiles files = new();
            PlanNavigator navigator = new(files.Plan);
            Assert.Equal("Not started.", PreviewText.Where(navigator));
            navigator.Start();

            Assert.Equal("Menu main (index 0), page 0, selected button 1 (Film)", PreviewText.Where(navigator));
            string registers = PreviewText.Registers(navigator);
            Assert.Contains("GPR5 audio choice 1", registers, StringComparison.Ordinal);
            Assert.Contains("GPR6 subtitle choice 0", registers, StringComparison.Ordinal);
            Assert.Contains("PSR10 button 1", registers, StringComparison.Ordinal);
        }
    }
}
