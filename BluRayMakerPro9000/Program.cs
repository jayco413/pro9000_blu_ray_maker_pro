using Avalonia;

namespace BluRayMakerPro9000
{
    /// <summary>Starts the desktop application.</summary>
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

        /// <summary>Configures Avalonia (also used by the designer and the UI tests).</summary>
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();
    }
}
