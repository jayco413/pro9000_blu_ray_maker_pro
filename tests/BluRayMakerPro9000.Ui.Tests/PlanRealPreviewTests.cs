using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using BluRayMakerPro9000.Windows.Plan;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>
    /// The preview of a real production plan named by <c>BDMAKER_REAL_PLAN</c>, opened read only (skipped when the
    /// variable is not set). The screenshots go to the test output folder, never next to the plan.
    /// </summary>
    public sealed class PlanRealPreviewTests
    {
        /// <summary>The variable that names the real disc plan.</summary>
        public const string PlanVariable = "BDMAKER_REAL_PLAN";

        /// <summary>Where the screenshot is written.</summary>
        public static readonly string ScreenshotPath = Path.Combine(ProjectTestFiles.OutputRoot, "preview-main.png");

        /// <summary>Where the screenshot of the first title with the in-film menu hint is written.</summary>
        public static readonly string TitleScreenshotPath = Path.Combine(ProjectTestFiles.OutputRoot, "preview-title-hint.png");

        [AvaloniaFact]
        public void TheRealMainMenuIsDrawnWithEveryImage()
        {
            string planPath = Environment.GetEnvironmentVariable(PlanVariable)?.Trim() ?? string.Empty;
            Assert.SkipUnless(planPath.Length > 0 && File.Exists(planPath), $"{PlanVariable} does not name an existing disc-plan.json.");
            using PlanPreviewView view = new(new PlanTestShell(), planPath);
            Window window = PlanTestUi.Host(view, 1500, 760);

            Assert.Null(view.Error);
            Assert.Equal(view.Navigator!.Plan.Menus[view.Navigator.Plan.TopMenu].Id, view.Navigator.State.MenuId);
            Assert.NotNull(view.Screen.Frame.Background);
            Assert.NotEmpty(view.Screen.Frame.Buttons);
            Assert.All(view.Screen.Frame.Buttons, b => Assert.NotNull(b.Image));
            Assert.DoesNotContain(view.Log, l => l.StartsWith("Image problem", StringComparison.Ordinal));

            using WriteableBitmap frame = PlanTestUi.Capture(window);
            Directory.CreateDirectory(Path.GetDirectoryName(ScreenshotPath)!);
            frame.Save(ScreenshotPath, PngBitmapEncoderOptions.Default);
            Assert.True(File.Exists(ScreenshotPath));

            // OK from the top menu until a title plays (for example main menu -> film menu -> Play); an arrow shows the hint.
            for (int i = 0; i < 3 && view.Navigator.State.Mode != Authoring.Simulation.PlayerMode.Title; i++)
            {
                view.Press(Authoring.Simulation.RemoteKey.Ok);
            }

            view.Press(Authoring.Simulation.RemoteKey.Up);
            Assert.Equal(Authoring.Simulation.PlayerMode.Title, view.Navigator.State.Mode);
            Assert.True(view.Navigator.State.Playback!.InFilmHintVisible);
            Assert.NotNull(view.Screen.Frame.Hint);
            PlanTestUi.Pump();
            using WriteableBitmap title = PlanTestUi.Capture(window);
            title.Save(TitleScreenshotPath, PngBitmapEncoderOptions.Default);
            window.Close();
        }
    }
}
