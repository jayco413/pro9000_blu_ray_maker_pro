using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Shell
{
    /// <summary>What the New Project dialog asks for.</summary>
    /// <param name="Slug">The project's short name.</param>
    /// <param name="DisplayName">The display name.</param>
    /// <param name="DiscTitle">The disc title, or null.</param>
    internal sealed record NewProjectRequest(string Slug, string DisplayName, string? DiscTitle);

    /// <summary>Asks for a new project's slug, name and disc title.</summary>
    internal sealed class NewProjectDialog : Window
    {
        private readonly TextBox _slug = new() { PlaceholderText = "sample-disc", Name = "SlugBox" };
        private readonly TextBox _name = new() { PlaceholderText = "Sample Disc", Name = "NameBox" };
        private readonly TextBox _discTitle = new() { PlaceholderText = "Optional: shown by players", Name = "DiscTitleBox" };
        private readonly TextBlock _error = new() { Foreground = Avalonia.Media.Brushes.Firebrick, TextWrapping = Avalonia.Media.TextWrapping.Wrap };

        /// <summary>Initializes a new instance of the <see cref="NewProjectDialog"/> class.</summary>
        public NewProjectDialog()
        {
            Title = "New project";
            Width = 460;
            SizeToContent = SizeToContent.Height;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;

            Button create = new() { Content = "Create", IsDefault = true, MinWidth = 80, Name = "CreateButton" };
            create.Click += (_, _) => Accept();
            Button cancel = new() { Content = "Cancel", IsCancel = true, MinWidth = 80 };
            cancel.Click += (_, _) => Close(null);

            Grid fields = new() { ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto"), RowSpacing = 8, ColumnSpacing = 10 };
            AddRow(fields, 0, "Short name (slug)", _slug);
            AddRow(fields, 1, "Display name", _name);
            AddRow(fields, 2, "Disc title", _discTitle);

            Content = new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = "The short name is used in file names and the keyword bar: lowercase letters, digits and dashes.", TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    fields,
                    _error,
                    new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { create, cancel } },
                },
            };
            Opened += (_, _) => _slug.Focus();
        }

        private static void AddRow(Grid grid, int row, string label, Control box)
        {
            TextBlock text = new() { Text = label, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(text, row);
            Grid.SetRow(box, row);
            Grid.SetColumn(box, 1);
            Avalonia.Automation.AutomationProperties.SetName(box, label);
            grid.Children.Add(text);
            grid.Children.Add(box);
        }

        private void Accept()
        {
            string slug = (_slug.Text ?? string.Empty).Trim();
            string name = (_name.Text ?? string.Empty).Trim();
            string? discTitle = string.IsNullOrWhiteSpace(_discTitle.Text) ? null : _discTitle.Text.Trim();
            if (!ProjectSlug.IsValid(slug))
            {
                _error.Text = "The short name must be lowercase letters, digits and dashes, starting with a letter.";
                return;
            }

            if (name.Length == 0)
            {
                _error.Text = "Give the project a display name.";
                return;
            }

            Close(new NewProjectRequest(slug, name, discTitle));
        }
    }
}
