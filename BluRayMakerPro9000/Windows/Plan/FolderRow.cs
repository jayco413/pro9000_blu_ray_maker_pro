using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>A labelled folder path with Choose (and optionally Clear) buttons, used by the budget and build windows.</summary>
    internal sealed class FolderRow : DockPanel
    {
        private readonly TextBlock _path;

        /// <summary>Initializes a new instance of the <see cref="FolderRow"/> class.</summary>
        /// <param name="name">The control name prefix, e.g. <c>BudgetClips</c>.</param>
        /// <param name="label">The label.</param>
        /// <param name="choose">Runs when Choose is clicked.</param>
        /// <param name="clear">Runs when Clear is clicked, or null for no Clear button.</param>
        public FolderRow(string name, string label, Func<Task> choose, Action? clear = null)
        {
            Name = name;
            Margin = new Thickness(0, 2);
            TextBlock caption = new() { Text = label, Width = 150, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.SemiBold };
            DockPanel.SetDock(caption, Dock.Left);
            Children.Add(caption);

            Button chooseButton = new() { Name = name + "Choose", Content = "Choose...", Margin = new Thickness(6, 0, 0, 0) };
            AutomationProperties.SetName(chooseButton, $"Choose {label.ToLowerInvariant()}");
            chooseButton.Click += async (_, _) => await choose();
            if (clear is not null)
            {
                Button clearButton = new() { Name = name + "Clear", Content = "Clear", Margin = new Thickness(6, 0, 0, 0) };
                AutomationProperties.SetName(clearButton, $"Clear {label.ToLowerInvariant()}");
                clearButton.Click += (_, _) => clear();
                DockPanel.SetDock(clearButton, Dock.Right);
                Children.Add(clearButton);
            }

            DockPanel.SetDock(chooseButton, Dock.Right);
            Children.Add(chooseButton);
            _path = new TextBlock { Name = name + "Path", VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.PrefixCharacterEllipsis };
            Children.Add(_path);
            Show(null);
        }

        /// <summary>Gets the path shown, or null.</summary>
        public string? Path { get; private set; }

        /// <summary>Shows a path (null: "not chosen").</summary>
        public void Show(string? path, string empty = "(not chosen)")
        {
            Path = path;
            _path.Text = path ?? empty;
            _path.Opacity = path is null ? 0.6 : 1;
            ToolTip.SetTip(_path, path);
        }
    }
}
