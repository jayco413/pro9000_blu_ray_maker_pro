using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000
{
    /// <summary>The application: loads the studio settings and opens the main window.</summary>
    public partial class App : Application
    {
        /// <inheritdoc />
        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        /// <inheritdoc />
        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                StudioSession session = StudioSession.ForProcess();
                MainWindow window = new(session, UiStateWriter.FromEnvironment());
                desktop.MainWindow = window;
                desktop.Exit += (_, _) => session.Dispose();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
