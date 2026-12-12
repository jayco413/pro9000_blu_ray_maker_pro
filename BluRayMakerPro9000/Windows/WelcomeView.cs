using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows
{
    /// <summary>The start page: what the program does, quick actions, and recent projects and plans.</summary>
    internal sealed class WelcomeView : UserControl
    {
        /// <summary>Initializes a new instance of the <see cref="WelcomeView"/> class.</summary>
        public WelcomeView(IStudioShell shell)
        {
            using Stream logoStream = AssetLoader.Open(new Uri("avares://BluRayMakerPro9000/Assets/AppIcon-1024.png"));
            Image logo = new() { Source = new Bitmap(logoStream), Width = 96, Height = 96, Margin = new Thickness(0, 0, 16, 0) };

            ListBox recent = new() { Name = "RecentList", Height = 150 };
            recent.ItemsSource = shell.Recent.Items.Select(i => i.Kind == "plan" ? $"Plan:  {i.Value}" : $"Project:  {i.Value}").ToList();
            recent.DoubleTapped += async (_, _) => await OpenRecentAsync(shell, recent.SelectedIndex);
            recent.KeyDown += async (_, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    await OpenRecentAsync(shell, recent.SelectedIndex);
                }
            };

            StackPanel body = new()
            {
                Margin = new Thickness(18),
                Spacing = 12,
                Children =
                {
                    new DockPanel
                    {
                        Children =
                        {
                            logo,
                            new StackPanel
                            {
                                VerticalAlignment = VerticalAlignment.Center,
                                Spacing = 6,
                                Children =
                                {
                                    ViewParts.Heading("Blu Ray Maker Pro 9000"),
                                    ViewParts.Hint("Make Blu-ray discs with real menus: keep projects in the database, design the menus, try them with a remote control, check that everything fits, and build the disc."),
                                },
                            },
                        },
                    },
                    ViewParts.Hint(shell.Session.LoadError is null
                        ? $"Environment {shell.Session.EnvironmentName}, database {shell.Session.DatabaseDescription}."
                        : $"The settings did not load, so project windows are unavailable: {shell.Session.LoadError} Disc plan windows still work.", "WelcomeStatus"),
                    new TextBlock { Text = "Recent", FontWeight = Avalonia.Media.FontWeight.SemiBold },
                    recent,
                    ViewParts.Hint("Tip: type a project name, a disc plan path or a keyword in the Go to bar (Ctrl+L)."),
                },
            };

            Content = ViewParts.Body(
                new ScrollViewer { Content = body },
                ViewParts.ButtonStrip(
                    ViewParts.IconButton("WelcomeProjects", "projects", "Projects", (_, _) => shell.Windows.Projects()),
                    ViewParts.IconButton("WelcomeOpenPlan", "open-plan", "Open disc plan", async (_, _) => await shell.GoAsync("open")),
                    ViewParts.IconButton("WelcomeDoctor", "doctor", "Doctor", (_, _) => shell.Windows.Doctor()),
                    ViewParts.IconButton("WelcomeHelp", "help", "Help", (_, _) => shell.Windows.Help())));
        }

        private static async Task OpenRecentAsync(IStudioShell shell, int index)
        {
            if (index < 0 || index >= shell.Recent.Items.Count)
            {
                return;
            }

            RecentItem item = shell.Recent.Items[index];
            if (item.Kind == "plan")
            {
                shell.OpenPlan(item.Value);
            }
            else
            {
                await shell.OpenProjectAsync(item.Value);
            }
        }
    }
}
