using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using JayCo413.AvaloniaMdi;

namespace BluRayMakerPro9000.Shell
{
    /// <summary>
    /// The main window: menu bar, the big toolbar, the keyword bar, the desktop the document windows live in, and the
    /// status bar.
    /// </summary>
    internal partial class MainWindow : Window, IStudioShell
    {
        private readonly RecentItems _recent;
        private string? _currentProject;
        private string? _currentPlan;

        /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class (designer only).</summary>
        public MainWindow()
            : this(StudioSession.Create(new AppSupport.Environment.SystemEnvironmentReader(), AppSupport.Credentials.PlatformSecretSource.Create(), new AppSupport.Diagnostics.SystemStudioFileSystem(), new AppSupport.Diagnostics.SystemToolRunner(), () => throw new InvalidOperationException("Designer")), null, new RecentItems(null))
        {
        }

        /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
        /// <param name="session">The studio session.</param>
        /// <param name="stateWriter">Writes window state for GUI tests, or null.</param>
        /// <param name="recent">Recent items; null for the user's own file.</param>
        public MainWindow(StudioSession session, UiStateWriter? stateWriter, RecentItems? recent = null)
        {
            Session = session;
            _recent = recent ?? new RecentItems(RecentItems.DefaultPath);
            InitializeComponent();
            Windows = new StudioWindows(Desktop, this);

            StatusEnvironment.Text = $"Environment: {session.EnvironmentName}";
            StatusActor.Text = $"Actor: {session.ActorName}";
            StatusDatabase.Text = session.DatabaseDescription;
            UpdateContext();
            RebuildRecentMenu();

            Desktop.WindowOpened += (_, _) => RebuildWindowMenu();
            Desktop.WindowClosed += (_, _) => RebuildWindowMenu();
            Desktop.ActiveWindowChanged += (_, _) => RebuildWindowMenu();
            RebuildWindowMenu();

            KeyBindings.Add(Binding(Key.P, KeyModifiers.Control, () => Windows.Projects()));
            KeyBindings.Add(Binding(Key.N, KeyModifiers.Control | KeyModifiers.Shift, () => _ = NewProjectAsync()));
            KeyBindings.Add(Binding(Key.O, KeyModifiers.Control, () => _ = OpenPlanAsync()));
            KeyBindings.Add(Binding(Key.F5, KeyModifiers.None, () => _ = WithPlanAsync(Windows.PlanPreview)));
            KeyBindings.Add(Binding(Key.F1, KeyModifiers.None, () => Windows.Help()));
            KeyBindings.Add(Binding(Key.L, KeyModifiers.Control, () => KeywordBox.Focus()));

            Opened += (_, _) =>
            {
                // On a screen smaller than the default size, start maximized instead of hanging off the screen.
                if (Screens.ScreenFromWindow(this) is { } screen
                    && (Width * screen.Scaling > screen.WorkingArea.Width || Height * screen.Scaling > screen.WorkingArea.Height))
                {
                    WindowState = WindowState.Maximized;
                }

                // After layout has settled, so the Welcome window is fitted to the desktop's real size.
                Dispatcher.UIThread.Post(() => Windows.Welcome(), DispatcherPriority.Background);
                if (session.LoadError is not null)
                {
                    SetStatus($"Settings not loaded: {session.LoadError}");
                }

                stateWriter?.Start(this);
            };
        }

        /// <inheritdoc />
        public StudioSession Session { get; }

        /// <inheritdoc />
        public StudioWindows Windows { get; }

        /// <inheritdoc />
        public RecentItems Recent => _recent;

        /// <inheritdoc />
        public void OpenPlan(string path)
        {
            CurrentPlan = path;
            Windows.PlanPreview(path);
        }

        /// <summary>Gets the desktop (GUI tests).</summary>
        public MdiDesktop MdiDesktop => Desktop;

        /// <summary>Gets the status bar message.</summary>
        public string StatusText => StatusMessage.Text ?? string.Empty;

        /// <inheritdoc />
        public string? CurrentProject
        {
            get => _currentProject;
            set
            {
                _currentProject = value;
                if (value is not null)
                {
                    _recent.Add("project", value);
                    RebuildRecentMenu();
                }

                UpdateContext();
            }
        }

        /// <inheritdoc />
        public string? CurrentPlan
        {
            get => _currentPlan;
            set
            {
                _currentPlan = value;
                if (value is not null)
                {
                    _recent.Add("plan", value);
                    RebuildRecentMenu();
                }

                UpdateContext();
            }
        }

        /// <inheritdoc />
        public void SetStatus(string message) => StatusMessage.Text = message;

        /// <inheritdoc />
        public async Task<string?> PickOpenFileAsync(string title, string filterName, params string[] patterns)
        {
            IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = title,
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType(filterName) { Patterns = patterns }, FilePickerFileTypes.All],
            });
            return files.Count == 0 ? null : files[0].TryGetLocalPath();
        }

        /// <inheritdoc />
        public async Task<string?> PickSaveFileAsync(string title, string suggestedName, string filterName, params string[] patterns)
        {
            IStorageFile? file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = title,
                SuggestedFileName = suggestedName,
                FileTypeChoices = [new FilePickerFileType(filterName) { Patterns = patterns }],
            });
            return file?.TryGetLocalPath();
        }

        /// <inheritdoc />
        public async Task<string?> PickFolderAsync(string title)
        {
            IReadOnlyList<IStorageFolder> folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
            return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
        }

        /// <inheritdoc />
        public Task<bool> ConfirmAsync(string title, string message) => MessageDialog.ShowAsync(this, title, message, "Yes", "No");

        /// <inheritdoc />
        public Task AlertAsync(string title, string message) => MessageDialog.ShowAsync(this, title, message, "OK", null);

        /// <inheritdoc />
        public async Task GoAsync(string? text)
        {
            KeywordTarget target = KeywordRouter.Parse(text, File.Exists, Directory.Exists);
            switch (target.Kind)
            {
                case KeywordTargetKind.None:
                    return;
                case KeywordTargetKind.Plan:
                    CurrentPlan = target.Value;
                    Windows.PlanPreview(target.Value);
                    break;
                case KeywordTargetKind.Keyword:
                    await RunKeywordAsync(target.Value);
                    break;
                case KeywordTargetKind.Project:
                    await OpenProjectAsync(target.Value);
                    break;
            }

            KeywordBox.Text = string.Empty;
        }

        /// <inheritdoc />
        public async Task OpenProjectAsync(string slug, ProjectTab tab = ProjectTab.Overview)
        {
            try
            {
                List<Domain.Models.Project> projects = await Session.Projects.ListProjectsAsync(includeArchived: true, CancellationToken.None);
                Domain.Models.Project? project = projects.FirstOrDefault(p => string.Equals(p.Slug, slug, StringComparison.OrdinalIgnoreCase));
                if (project is null)
                {
                    SetStatus($"No project or keyword \"{slug}\". Type help for the keywords.");
                    return;
                }

                CurrentProject = project.Slug;
                Windows.ProjectExplorer(project.Slug, tab);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                SetStatus($"Could not open the project: {ex.Message}");
            }
        }

        private static KeyBinding Binding(Key key, KeyModifiers modifiers, Action action) =>
            new() { Gesture = new KeyGesture(key, modifiers), Command = new RelayCommand(action) };

        private async Task RunKeywordAsync(string keyword)
        {
            switch (keyword)
            {
                case "welcome": Windows.Welcome(); break;
                case "projects": Windows.Projects(); break;
                case "new": await NewProjectAsync(); break;
                case "titles": await WithProjectAsync(ProjectTab.Titles); break;
                case "chapters": await WithProjectAsync(ProjectTab.Chapters); break;
                case "assets": await WithProjectAsync(ProjectTab.Assets); break;
                case "validate": await WithProjectAsync(ProjectTab.Validation); break;
                case "menus": await WithProjectMenusAsync(); break;
                case "open": await OpenPlanAsync(); break;
                case "preview": await WithPlanAsync(Windows.PlanPreview); break;
                case "check": await WithPlanAsync(Windows.PlanCheck); break;
                case "budget": await WithPlanAsync(Windows.Budget); break;
                case "build": await WithPlanAsync(Windows.Build); break;
                case "doctor": Windows.Doctor(); break;
                case "cascade": Desktop.Cascade(); break;
                case "tile": Desktop.Tile(MdiTileOrientation.Vertical); break;
                case "help": Windows.Help(); break;
                case "about": Windows.About(); break;
            }
        }

        private async Task NewProjectAsync()
        {
            NewProjectDialog dialog = new();
            NewProjectRequest? request = await dialog.ShowDialog<NewProjectRequest?>(this);
            if (request is null)
            {
                return;
            }

            try
            {
                Domain.Models.Project project = await Session.Projects.CreateProjectAsync(request.Slug, request.DisplayName, request.DiscTitle, CancellationToken.None);
                SetStatus($"Created project {project.Slug}.");
                CurrentProject = project.Slug;
                Windows.ProjectExplorer(project.Slug, ProjectTab.Overview);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await AlertAsync("New project", ex.Message);
            }
        }

        private async Task OpenPlanAsync()
        {
            string? path = await PickOpenFileAsync("Open a disc plan", "Disc plans", "*.json");
            if (path is not null)
            {
                CurrentPlan = path;
                Windows.PlanPreview(path);
            }
        }

        private async Task WithPlanAsync(Func<string, MdiWindow> open)
        {
            if (CurrentPlan is null)
            {
                string? path = await PickOpenFileAsync("Which disc plan?", "Disc plans", "*.json");
                if (path is null)
                {
                    return;
                }

                CurrentPlan = path;
            }

            open(CurrentPlan);
        }

        private async Task WithProjectAsync(ProjectTab tab)
        {
            if (CurrentProject is null)
            {
                Windows.Projects();
                SetStatus("Choose a project first: double-click one in the list.");
                return;
            }

            await OpenProjectAsync(CurrentProject, tab);
        }

        private Task WithProjectMenusAsync()
        {
            if (CurrentProject is null)
            {
                Windows.Projects();
                SetStatus("Choose a project first: double-click one in the list.");
            }
            else
            {
                Windows.MenuDesigner(CurrentProject);
            }

            return Task.CompletedTask;
        }

        private void UpdateContext()
        {
            string project = _currentProject ?? "none";
            string plan = _currentPlan is null ? "none" : StudioWindows.PlanLabel(_currentPlan);
            StatusContext.Text = $"Project: {project}   Plan: {plan}";
        }

        private void RebuildRecentMenu()
        {
            List<MenuItem> items = [];
            foreach (RecentItem item in _recent.Items)
            {
                RecentItem target = item;
                MenuItem menuItem = new() { Header = item.Kind == "plan" ? $"Plan: {item.Value}" : $"Project: {item.Value}" };
                menuItem.Click += async (_, _) =>
                {
                    if (target.Kind == "plan")
                    {
                        CurrentPlan = target.Value;
                        Windows.PlanPreview(target.Value);
                    }
                    else
                    {
                        await OpenProjectAsync(target.Value);
                    }
                };
                items.Add(menuItem);
            }

            RecentMenu.ItemsSource = items.Count == 0 ? [new MenuItem { Header = "(nothing yet)", IsEnabled = false }] : items;
        }

        private void RebuildWindowMenu()
        {
            List<object> items =
            [
                MenuItemFor("_Cascade", Desktop.Cascade),
                MenuItemFor("Tile _side by side", () => Desktop.Tile(MdiTileOrientation.Vertical)),
                MenuItemFor("Tile s_tacked", () => Desktop.Tile(MdiTileOrientation.Horizontal)),
                MenuItemFor("Close _all", () => Desktop.CloseAll()),
            ];
            if (Desktop.Windows.Count > 0)
            {
                items.Add(new Separator());
            }

            int number = 1;
            foreach (MdiWindow window in Desktop.Windows)
            {
                MdiWindow target = window;
                MenuItem item = MenuItemFor($"_{number++} {window.Title}", () =>
                {
                    if (target.WindowState == MdiWindowState.Minimized)
                    {
                        target.Restore();
                    }

                    target.Activate();
                });
                item.ToggleType = MenuItemToggleType.CheckBox;
                item.IsChecked = window.IsActive;
                items.Add(item);
            }

            WindowMenu.ItemsSource = items;
        }

        private static MenuItem MenuItemFor(string header, Action action)
        {
            MenuItem item = new() { Header = header };
            item.Click += (_, _) => action();
            return item;
        }

        private void OnKeywordKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                _ = GoAsync(KeywordBox.Text);
            }
        }

        private void OnGo(object? sender, RoutedEventArgs e) => _ = GoAsync(KeywordBox.Text);

        private void OnNewProject(object? sender, RoutedEventArgs e) => _ = NewProjectAsync();

        private void OnProjects(object? sender, RoutedEventArgs e) => Windows.Projects();

        private void OnOpenPlan(object? sender, RoutedEventArgs e) => _ = OpenPlanAsync();

        private void OnExit(object? sender, RoutedEventArgs e) => Close();

        private void OnTitles(object? sender, RoutedEventArgs e) => _ = WithProjectAsync(ProjectTab.Titles);

        private void OnChapters(object? sender, RoutedEventArgs e) => _ = WithProjectAsync(ProjectTab.Chapters);

        private void OnAssets(object? sender, RoutedEventArgs e) => _ = WithProjectAsync(ProjectTab.Assets);

        private void OnMenus(object? sender, RoutedEventArgs e) => _ = WithProjectMenusAsync();

        private void OnValidateProject(object? sender, RoutedEventArgs e) => _ = WithProjectAsync(ProjectTab.Validation);

        private void OnPreview(object? sender, RoutedEventArgs e) => _ = WithPlanAsync(Windows.PlanPreview);

        private void OnValidate(object? sender, RoutedEventArgs e) => _ = WithPlanAsync(Windows.PlanCheck);

        private void OnBudget(object? sender, RoutedEventArgs e) => _ = WithPlanAsync(Windows.Budget);

        private void OnBuild(object? sender, RoutedEventArgs e) => _ = WithPlanAsync(Windows.Build);

        private void OnDoctor(object? sender, RoutedEventArgs e) => Windows.Doctor();

        private void OnHelp(object? sender, RoutedEventArgs e) => Windows.Help();

        private void OnAbout(object? sender, RoutedEventArgs e) => Windows.About();

        private void OnCascade(object? sender, RoutedEventArgs e) => Desktop.Cascade();

        private void OnTileVertical(object? sender, RoutedEventArgs e) => Desktop.Tile(MdiTileOrientation.Vertical);

        private void OnTileHorizontal(object? sender, RoutedEventArgs e) => Desktop.Tile(MdiTileOrientation.Horizontal);

        private void OnCloseAll(object? sender, RoutedEventArgs e) => Desktop.CloseAll();
    }
}
