using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows
{
    /// <summary>The keywords of the Go to bar (click one to run it) and the keyboard shortcuts.</summary>
    internal sealed class HelpView : UserControl
    {
        private static readonly (string Keys, string What)[] Shortcuts =
        [
            ("Ctrl+L", "Go to bar"),
            ("Ctrl+P", "Projects"),
            ("Ctrl+Shift+N", "New project"),
            ("Ctrl+O", "Open a disc plan"),
            ("F5", "Preview the current plan"),
            ("F1", "This help"),
            ("Ctrl+Tab / Ctrl+Shift+Tab", "Next / previous window"),
            ("Ctrl+F4", "Close the window"),
            ("Double-click a title bar", "Maximize or restore"),
        ];

        /// <summary>Initializes a new instance of the <see cref="HelpView"/> class.</summary>
        public HelpView(IStudioShell shell)
        {
            StackPanel body = new() { Margin = new Thickness(14), Spacing = 4 };
            body.Children.Add(ViewParts.Heading("Keywords"));
            body.Children.Add(ViewParts.Hint("Type one in the Go to bar, or click it here. A project's short name or a disc plan's path works too."));
            foreach ((string keyword, string description) in KeywordRouter.Keywords)
            {
                Button run = new() { Content = keyword, Width = 90, Name = $"Keyword_{keyword}" };
                run.Click += async (_, _) => await shell.GoAsync(keyword);
                body.Children.Add(new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    Children = { run, new TextBlock { Text = description, VerticalAlignment = VerticalAlignment.Center } },
                });
            }

            body.Children.Add(new Border { Height = 10 });
            body.Children.Add(ViewParts.Heading("Shortcuts"));
            foreach ((string keys, string what) in Shortcuts)
            {
                body.Children.Add(new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new TextBlock { Text = keys, Width = 200, FontWeight = Avalonia.Media.FontWeight.SemiBold },
                        new TextBlock { Text = what },
                    },
                });
            }

            Content = new ScrollViewer { Content = body };
        }
    }
}
