using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using BluRayMakerPro9000.Domain.Validation;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>Builders shared by the project explorer sections and the menu designer: labeled forms and issue lists.</summary>
    internal static class ProjectForms
    {
        /// <summary>
        /// A form of labeled fields laid out in <paramref name="columns"/> label/field pairs per row. Each field gets its
        /// label as automation name.
        /// </summary>
        public static Grid Form(int columns, params (string Label, Control Field)[] fields)
        {
            ArgumentNullException.ThrowIfNull(fields);
            Grid grid = new() { ColumnSpacing = 8, RowSpacing = 6 };
            for (int c = 0; c < columns; c++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
                grid.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            }

            int rows = (fields.Length + columns - 1) / columns;
            for (int r = 0; r < rows; r++)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }

            for (int i = 0; i < fields.Length; i++)
            {
                (string label, Control field) = fields[i];
                int row = i / columns;
                int column = (i % columns) * 2;
                TextBlock text = new() { Text = label, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetRow(text, row);
                Grid.SetColumn(text, column);
                Grid.SetRow(field, row);
                Grid.SetColumn(field, column + 1);
                if (string.IsNullOrEmpty(AutomationProperties.GetName(field)))
                {
                    AutomationProperties.SetName(field, label);
                }

                grid.Children.Add(text);
                grid.Children.Add(field);
            }

            return grid;
        }

        /// <summary>A named text box.</summary>
        public static TextBox Box(string name, string? placeholder = null) => new() { Name = name, PlaceholderText = placeholder };

        /// <summary>A named drop-down of choices.</summary>
        public static ComboBox Combo<T>(string name, IEnumerable<Choice<T>> choices)
        {
            ComboBox combo = new() { Name = name, HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = choices.ToList() };
            combo.SelectedIndex = 0;
            return combo;
        }

        /// <summary>The choices of an enum, labeled with spaced member names.</summary>
        public static IEnumerable<Choice<T>> EnumChoices<T>()
            where T : struct, Enum
        {
            return Enum.GetValues<T>().Select(value => new Choice<T>(value, Spaced(value.ToString())));
        }

        /// <summary>Selects the choice whose value equals <paramref name="value"/> (or nothing).</summary>
        public static void Select<T>(ComboBox combo, T value)
        {
            ArgumentNullException.ThrowIfNull(combo);
            combo.SelectedItem = (combo.ItemsSource as IEnumerable<Choice<T>>)?.FirstOrDefault(c => EqualityComparer<T>.Default.Equals(c.Value, value));
        }

        /// <summary>The value of the selected choice, or <paramref name="fallback"/>.</summary>
        public static T Selected<T>(ComboBox combo, T fallback)
        {
            ArgumentNullException.ThrowIfNull(combo);
            return combo.SelectedItem is Choice<T> choice ? choice.Value : fallback;
        }

        /// <summary>Fills a panel with issues, each with a colored severity word.</summary>
        public static void FillIssues(Panel panel, IEnumerable<ValidationIssue> issues)
        {
            ArgumentNullException.ThrowIfNull(panel);
            ArgumentNullException.ThrowIfNull(issues);
            panel.Children.Clear();
            foreach (ValidationIssue issue in issues)
            {
                panel.Children.Add(IssueRow(issue));
            }
        }

        /// <summary>One issue: severity word, where, and what.</summary>
        public static Control IssueRow(ValidationIssue issue)
        {
            ArgumentNullException.ThrowIfNull(issue);
            bool error = issue.Severity == ValidationSeverity.Error;
            DockPanel row = new() { Classes = { "issue" } };
            TextBlock word = ViewParts.StatusWord(error ? "ERROR" : "WARNING", error ? ViewParts.FailedBrush : ViewParts.WarningBrush);
            word.Width = 76;
            row.Children.Add(word);
            row.Children.Add(new SelectableTextBlock
            {
                Text = $"{issue.Path}: {issue.Message}",
                TextWrapping = TextWrapping.Wrap,
            });
            ToolTip.SetTip(row, issue.Code);
            return row;
        }

        /// <summary>Inserts spaces before capitals: <c>NeedsClearance</c> becomes <c>Needs clearance</c>.</summary>
        public static string Spaced(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            System.Text.StringBuilder text = new();
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]))
                {
                    text.Append(' ').Append(char.ToLowerInvariant(name[i]));
                }
                else
                {
                    text.Append(name[i]);
                }
            }

            return text.ToString();
        }

        /// <summary>A small text button for the side panels.</summary>
        public static Button SmallButton(string name, string label, EventHandler<Avalonia.Interactivity.RoutedEventArgs> click, string? tip = null)
        {
            Button button = new() { Name = name, Content = label, Padding = new Thickness(8, 2) };
            AutomationProperties.SetName(button, label);
            if (tip is not null)
            {
                ToolTip.SetTip(button, tip);
            }

            button.Click += click;
            return button;
        }
    }
}
