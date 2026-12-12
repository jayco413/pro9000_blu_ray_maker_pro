using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>
    /// The explorer of one project: a navigation panel on the left (Overview, Titles, Chapters, Assets, Validation and a
    /// link to the menu designer) and the chosen section on the right, each section with its own button strip. Sections
    /// are created on first use and reload from the database each time they are shown.
    /// </summary>
    internal sealed class ProjectExplorerView : UserControl
    {
        private static readonly (ProjectTab Tab, string Label, string Icon)[] Tabs =
        [
            (ProjectTab.Overview, "Overview", "projects"),
            (ProjectTab.Titles, "Titles", "titles"),
            (ProjectTab.Chapters, "Chapters", "chapters"),
            (ProjectTab.Assets, "Assets", "assets"),
            (ProjectTab.Validation, "Validation", "validate"),
        ];

        private readonly IStudioShell _shell;
        private readonly string _slug;
        private readonly ListBox _nav = new() { Name = "ProjectNav" };
        private readonly ContentControl _host = new() { Name = "ProjectSectionHost" };
        private readonly Dictionary<ProjectTab, ProjectSection> _sections = [];

        /// <summary>Initializes a new instance of the <see cref="ProjectExplorerView"/> class.</summary>
        public ProjectExplorerView(IStudioShell shell, string slug, ProjectTab tab)
        {
            _shell = shell;
            _slug = slug;
            foreach ((ProjectTab value, string label, string icon) in Tabs)
            {
                ListBoxItem item = new()
                {
                    Name = $"Nav{value}",
                    Tag = value,
                    Padding = new Thickness(8, 6),
                    Content = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 8,
                        Children =
                        {
                            new Image { Source = StudioWindows.Icon(icon), Width = 24, Height = 24 },
                            new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.SemiBold },
                        },
                    },
                };
                AutomationProperties.SetName(item, label);
                _nav.Items.Add(item);
            }

            _nav.SelectionChanged += (_, _) =>
            {
                if (_nav.SelectedItem is ListBoxItem { Tag: ProjectTab selected })
                {
                    Show(selected);
                }
            };

            Button menus = new()
            {
                Name = "NavMenus",
                Margin = new Thickness(6, 4),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    Children =
                    {
                        new Image { Source = StudioWindows.Icon("menus"), Width = 24, Height = 24 },
                        new TextBlock { Text = "Menus...", VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.SemiBold },
                    },
                },
            };
            AutomationProperties.SetName(menus, "Menus...");
            ToolTip.SetTip(menus, "Open the menu designer of this project");
            menus.Click += (_, _) => _shell.Windows.MenuDesigner(_slug);

            DockPanel navPanel = new() { Width = 170 };
            TextBlock caption = new() { Text = slug, FontWeight = FontWeight.Bold, Margin = new Thickness(10, 10, 10, 6), TextTrimming = TextTrimming.CharacterEllipsis };
            caption.Classes.Add("navcaption");
            DockPanel.SetDock(caption, Dock.Top);
            DockPanel.SetDock(menus, Dock.Bottom);
            navPanel.Children.Add(caption);
            navPanel.Children.Add(menus);
            navPanel.Children.Add(_nav);
            Border nav = new()
            {
                Child = navPanel,
                Background = new SolidColorBrush(Color.Parse("#FFE3E9F5")),
                BorderBrush = new SolidColorBrush(Color.Parse("#FFB8C2D6")),
                BorderThickness = new Thickness(0, 0, 1, 0),
            };

            DockPanel root = new();
            DockPanel.SetDock(nav, Dock.Left);
            root.Children.Add(nav);
            root.Children.Add(_host);
            Content = root;
            ShowTab(tab);
        }

        /// <summary>Gets the tab shown.</summary>
        public ProjectTab CurrentTab { get; private set; }

        /// <summary>Gets the section shown.</summary>
        public ProjectSection? CurrentSection => _host.Content as ProjectSection;

        /// <summary>Shows a tab (also called when the explorer is asked for again while open).</summary>
        public void ShowTab(ProjectTab tab)
        {
            ListBoxItem? item = _nav.Items.OfType<ListBoxItem>().FirstOrDefault(i => i.Tag is ProjectTab t && t == tab);
            if (item is not null && !ReferenceEquals(_nav.SelectedItem, item))
            {
                _nav.SelectedItem = item;
            }
            else
            {
                Show(tab);
            }
        }

        /// <summary>Gets a section, creating it on first use.</summary>
        public T Section<T>(ProjectTab tab)
            where T : ProjectSection
        {
            return (T)GetSection(tab);
        }

        private ProjectSection GetSection(ProjectTab tab)
        {
            if (!_sections.TryGetValue(tab, out ProjectSection? section))
            {
                section = tab switch
                {
                    ProjectTab.Titles => new ProjectTitlesSection(_shell, _slug),
                    ProjectTab.Chapters => new ProjectChaptersSection(_shell, _slug),
                    ProjectTab.Assets => new ProjectAssetsSection(_shell, _slug),
                    ProjectTab.Validation => new ProjectValidationSection(_shell, _slug),
                    _ => new ProjectOverviewSection(_shell, _slug),
                };
                _sections[tab] = section;
            }

            return section;
        }

        private void Show(ProjectTab tab)
        {
            ProjectSection section = GetSection(tab);
            CurrentTab = tab;
            _host.Content = section;
            _ = section.RefreshAsync();
        }
    }
}
