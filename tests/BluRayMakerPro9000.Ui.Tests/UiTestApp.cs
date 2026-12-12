using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(BluRayMakerPro9000.Ui.Tests.UiTestApp))]

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>
    /// Runs the tests in the real application (its theme, MDI resources and shell styles) on the headless platform,
    /// drawing with Skia so screenshots show real pixels.
    /// </summary>
    public static class UiTestApp
    {
        /// <summary>Configures the headless platform (used by the test framework).</summary>
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
