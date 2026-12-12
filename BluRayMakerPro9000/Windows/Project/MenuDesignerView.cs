using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Navigation;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Shell;
using JayCo413.AvaloniaMdi;
using Menu = BluRayMakerPro9000.Domain.Models.Menu;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>
    /// The menu designer of one project: menus and pages on the left, the WYSIWYG page in the middle, the selected element's
    /// properties on the right. Edits are kept on screen until Save, which writes the changed menu, page and elements through
    /// <see cref="StudioMenuService"/>; a change that would add a menu-rule error is refused and its issues are listed.
    /// Adding, deleting and switching menus or pages save pending changes first.
    /// </summary>
    internal sealed class MenuDesignerView : UserControl, IDisposable
    {
        /// <summary>The action a new button gets.</summary>
        public const string DefaultAction = "{\"kind\":\"return_to_menu\"}";

        private readonly IStudioShell _shell;
        private readonly string _slug;
        private readonly Dictionary<Guid, Bitmap?> _bitmaps = [];

        private readonly ListBox _menuList = new() { Name = "MenuList", MinHeight = 80 };
        private readonly TextBox _menuName = ProjectForms.Box("MenuName");
        private readonly ComboBox _menuKind = ProjectForms.Combo("MenuKind", ProjectForms.EnumChoices<MenuKind>());
        private readonly ListBox _pageList = new() { Name = "PageList", MinHeight = 80 };
        private readonly TextBox _pageName = ProjectForms.Box("PageName");
        private readonly TextBox _pageNumber = ProjectForms.Box("PageNumber");
        private readonly ComboBox _pageBackground = new() { Name = "PageBackground", HorizontalAlignment = HorizontalAlignment.Stretch };

        private readonly MenuCanvas _canvas = new();
        private readonly CheckBox _showNavigation = new() { Name = "ShowNavigation", Content = "Show navigation" };
        private readonly TextBlock _dirty = new() { Name = "DesignerDirty", Foreground = ViewParts.WarningBrush, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 120, TextAlignment = TextAlignment.Right };
        private readonly TextBlock _backgroundNote = ViewParts.Hint(string.Empty, "BackgroundNote");

        private readonly TextBox _elementName = ProjectForms.Box("ElementName");
        private readonly ComboBox _elementKind = ProjectForms.Combo("ElementKind", ProjectForms.EnumChoices<MenuElementKind>());
        private readonly TextBox _elementLabel = ProjectForms.Box("ElementLabel");
        private readonly TextBox _x = ProjectForms.Box("ElementX");
        private readonly TextBox _y = ProjectForms.Box("ElementY");
        private readonly TextBox _width = ProjectForms.Box("ElementWidth");
        private readonly TextBox _height = ProjectForms.Box("ElementHeight");
        private readonly ComboBox _up = new() { Name = "NeighborUp", HorizontalAlignment = HorizontalAlignment.Stretch };
        private readonly ComboBox _down = new() { Name = "NeighborDown", HorizontalAlignment = HorizontalAlignment.Stretch };
        private readonly ComboBox _left = new() { Name = "NeighborLeft", HorizontalAlignment = HorizontalAlignment.Stretch };
        private readonly ComboBox _right = new() { Name = "NeighborRight", HorizontalAlignment = HorizontalAlignment.Stretch };
        private readonly TextBox _action = new() { Name = "ElementAction", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 56, FontFamily = new FontFamily("monospace"), FontSize = 11 };
        private readonly TextBlock _actionCheck = ViewParts.Hint(string.Empty, "ElementActionCheck");
        private readonly CheckBox _default = new() { Name = "ElementDefault", Content = "Selected when the page opens" };
        private readonly StackPanel _properties = new() { Spacing = 6 };
        private readonly TextBlock _noSelection = ViewParts.Hint("Click an element on the page to edit it, or add one with the buttons below.", "NoSelection");

        private readonly TextBlock _message = ViewParts.Hint(string.Empty, "DesignerMessage");
        private readonly StackPanel _issues = new() { Name = "DesignerIssues", Spacing = 2 };

        private List<Menu> _menus = [];
        private List<Asset> _assets = [];
        private MenuDesign? _design;
        private MenuPageDesign? _page;
        private Dictionary<Guid, MenuElement> _original = [];
        private Guid? _originalDefault;
        private bool _suppress;
        private bool _loaded;
        private bool _closeConfirmed;

        /// <summary>Initializes a new instance of the <see cref="MenuDesignerView"/> class.</summary>
        public MenuDesignerView(IStudioShell shell, string slug)
        {
            _shell = shell;
            _slug = slug;
            _menuList.ItemTemplate = new FuncDataTemplate<Menu>((menu, _) => new TextBlock { Text = menu is null ? string.Empty : $"{menu.MenuName}  ({ProjectForms.Spaced(menu.MenuKind.ToString())})" });
            _pageList.ItemTemplate = new FuncDataTemplate<MenuPage>((page, _) => new TextBlock { Text = page is null ? string.Empty : $"{page.PageNumber}: {page.PageName}" });
            _menuList.SelectionChanged += (_, _) => OnMenuPicked();
            _pageList.SelectionChanged += (_, _) => OnPagePicked();
            foreach (Control field in new Control[] { _menuName, _pageName, _pageNumber })
            {
                ((TextBox)field).TextChanged += (_, _) => FieldsChanged();
            }

            _menuKind.SelectionChanged += (_, _) => FieldsChanged();
            _pageBackground.SelectionChanged += (_, _) =>
            {
                FieldsChanged();
                if (!_suppress)
                {
                    ShowBackground();
                }
            };

            _canvas.SelectionChanged += (_, _) => FillProperties();
            _canvas.ElementChanged += (_, element) => ElementMoved(element);
            _showNavigation.IsCheckedChanged += (_, _) =>
            {
                _canvas.ShowNavigation = _showNavigation.IsChecked == true;
                _canvas.InvalidateVisual();
            };

            WireProperties();
            Content = BuildLayout();
            AttachedToVisualTree += (_, _) =>
            {
                if (!_loaded)
                {
                    _loaded = true;
                    _ = Start(() => Run(() => LoadAsync(null, null, null)));
                }
            };
        }

        /// <summary>Gets the canvas (tests).</summary>
        public MenuCanvas Canvas => _canvas;

        /// <summary>Gets the menu list (tests).</summary>
        public ListBox MenuList => _menuList;

        /// <summary>Gets the page list (tests).</summary>
        public ListBox PageList => _pageList;

        /// <summary>Gets the message line.</summary>
        public TextBlock Message => _message;

        /// <summary>Gets the issue list.</summary>
        public StackPanel Issues => _issues;

        /// <summary>Gets the last load or action, so tests can wait for it.</summary>
        public Task Pending { get; private set; } = Task.CompletedTask;

        /// <summary>Gets the menu shown.</summary>
        public Menu? CurrentMenu => _design?.Menu;

        /// <summary>Gets the page shown.</summary>
        public MenuPage? CurrentPage => _page?.Page;

        /// <summary>Gets whether there are changes not yet saved.</summary>
        public bool IsDirty
        {
            get
            {
                if (_design is null || _page is null)
                {
                    return false;
                }

                bool elements = _canvas.Elements.Count != _original.Count
                    || _canvas.Elements.Any(e => !_original.TryGetValue(e.MenuElementId, out MenuElement? o) || o != e);
                return elements || _canvas.DefaultId != _originalDefault || EditedMenu() != _design.Menu || EditedPage() != _page.Page;
            }
        }

        /// <summary>Saves every pending change (the Save button).</summary>
        public Task SaveAsync() => Start(() => Run(async () => await SaveChangesAsync()));

        /// <summary>Reloads everything from the database, dropping unsaved changes.</summary>
        public Task ReloadAsync() => Start(() => Run(() => LoadAsync(_design?.Menu.MenuId, _page?.Page.MenuPageId, _canvas.SelectedId)));

        /// <summary>Asks before closing the window with unsaved changes (wired to the window's Closing event).</summary>
        public void HandleClosing(MdiWindow window, CancelEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(window);
            ArgumentNullException.ThrowIfNull(e);
            if (_closeConfirmed || !IsDirty)
            {
                return;
            }

            e.Cancel = true;
            _ = ConfirmCloseAsync(window);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (Bitmap? bitmap in _bitmaps.Values)
            {
                bitmap?.Dispose();
            }

            _bitmaps.Clear();
        }

        private static bool TryInt(string? text, out int value) => int.TryParse((text ?? string.Empty).Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

        private Control BuildLayout()
        {
            // Left: menus and pages.
            StackPanel left = new() { Spacing = 6, Margin = new Thickness(8) };
            left.Children.Add(ViewParts.Heading("Menus"));
            left.Children.Add(_menuList);
            left.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                Children =
                {
                    ProjectForms.SmallButton("MenuAdd", "Add menu", async (_, _) => await Start(() => Run(AddMenuAsync)), "Add a menu with one page"),
                    ProjectForms.SmallButton("MenuDelete", "Delete", async (_, _) => await Start(DeleteMenuAsync), "Delete the menu with its pages"),
                },
            });
            left.Children.Add(ProjectForms.Form(1, ("Name", _menuName), ("Kind", _menuKind)));
            TextBlock pages = ViewParts.Heading("Pages");
            pages.Margin = new Thickness(0, 8, 0, 0);
            left.Children.Add(pages);
            left.Children.Add(_pageList);
            left.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                Children =
                {
                    ProjectForms.SmallButton("PageAdd", "Add page", async (_, _) => await Start(() => Run(AddPageAsync)), "Add a page to the menu"),
                    ProjectForms.SmallButton("PageDelete", "Delete", async (_, _) => await Start(DeletePageAsync), "Delete the page with its elements"),
                },
            });
            left.Children.Add(ProjectForms.Form(1, ("Name", _pageName), ("Number", _pageNumber), ("Background", _pageBackground)));
            Border leftPanel = SidePanel(new ScrollViewer { Content = left }, 230, new Thickness(0, 0, 1, 0));

            // Right: element properties.
            _properties.Children.Add(ProjectForms.Form(1, ("Name", _elementName), ("Kind", _elementKind), ("Label", _elementLabel)));
            _properties.Children.Add(ProjectForms.Form(2, ("X", _x), ("Y", _y), ("W", _width), ("H", _height)));
            _properties.Children.Add(ViewParts.Hint("Arrow-key neighbours (buttons on this page):"));
            _properties.Children.Add(ProjectForms.Form(1, ("Up", _up), ("Down", _down), ("Left", _left), ("Right", _right)));
            _properties.Children.Add(new TextBlock { Text = "Action (JSON)" });
            _properties.Children.Add(_action);
            _properties.Children.Add(_actionCheck);
            _properties.Children.Add(_default);
            StackPanel right = new() { Spacing = 6, Margin = new Thickness(8) };
            right.Children.Add(ViewParts.Heading("Element"));
            right.Children.Add(_noSelection);
            right.Children.Add(_properties);
            Border rightPanel = SidePanel(new ScrollViewer { Content = right }, 280, new Thickness(1, 0, 0, 0));

            // Center: options, canvas, background note, messages.
            DockPanel bar = new() { Margin = new Thickness(8, 4) };
            DockPanel.SetDock(_showNavigation, Dock.Left);
            DockPanel.SetDock(_dirty, Dock.Right);
            bar.Children.Add(_showNavigation);
            bar.Children.Add(_dirty);
            TextBlock help = ViewParts.Hint("  Drag to move, drag the orange corner to resize (8-px grid; hold Shift for free placement). Arrow keys nudge.");
            help.TextWrapping = TextWrapping.NoWrap;
            help.TextTrimming = TextTrimming.CharacterEllipsis;
            help.VerticalAlignment = VerticalAlignment.Center;
            ToolTip.SetTip(help, help.Text);
            bar.Children.Add(help);
            StackPanel below = new() { Spacing = 2, Margin = new Thickness(8, 4) };
            below.Children.Add(_backgroundNote);
            below.Children.Add(_message);
            below.Children.Add(new ScrollViewer { Content = _issues, MaxHeight = 110 });
            DockPanel center = new();
            DockPanel.SetDock(bar, Dock.Top);
            DockPanel.SetDock(below, Dock.Bottom);
            center.Children.Add(bar);
            center.Children.Add(below);
            center.Children.Add(_canvas);

            DockPanel body = new();
            DockPanel.SetDock(leftPanel, Dock.Left);
            DockPanel.SetDock(rightPanel, Dock.Right);
            body.Children.Add(leftPanel);
            body.Children.Add(rightPanel);
            body.Children.Add(center);

            return ViewParts.Body(
                body,
                ViewParts.ButtonStrip(
                    ViewParts.IconButton("ElementAddButton", "new", "Add button", async (_, _) => await Start(() => Run(() => AddElementAsync(MenuElementKind.Button))), "Add a button to the page"),
                    ViewParts.IconButton("ElementAddText", "titles", "Add text", async (_, _) => await Start(() => Run(() => AddElementAsync(MenuElementKind.Text))), "Add a text element to the page"),
                    ViewParts.IconButton("ElementDelete", "doctor", "Delete element", async (_, _) => await Start(DeleteElementAsync), "Delete the selected element"),
                    ViewParts.IconButton("DesignerSave", "validate", "Save", async (_, _) => await SaveAsync(), "Save the menu, page and element changes"),
                    ViewParts.IconButton("DesignerReload", "projects", "Revert", async (_, _) => await ReloadAsync(), "Drop unsaved changes and reload")));
        }

        private static Border SidePanel(Control child, double width, Thickness border)
        {
            return new Border
            {
                Child = child,
                Width = width,
                Background = new SolidColorBrush(Color.Parse("#FFF2F5FA")),
                BorderBrush = new SolidColorBrush(Color.Parse("#FFB8C2D6")),
                BorderThickness = border,
            };
        }

        private void WireProperties()
        {
            _elementName.TextChanged += (_, _) => Apply(e => e with { ElementName = _elementName.Text ?? string.Empty });
            _elementLabel.TextChanged += (_, _) => Apply(e => e with { LabelText = string.IsNullOrEmpty(_elementLabel.Text) ? null : _elementLabel.Text });
            _elementKind.SelectionChanged += (_, _) => Apply(e => e with { ElementKind = ProjectForms.Selected(_elementKind, e.ElementKind) });
            _x.TextChanged += (_, _) => Apply(e => TryInt(_x.Text, out int v) ? e with { X = v } : e);
            _y.TextChanged += (_, _) => Apply(e => TryInt(_y.Text, out int v) ? e with { Y = v } : e);
            _width.TextChanged += (_, _) => Apply(e => TryInt(_width.Text, out int v) ? e with { Width = v } : e);
            _height.TextChanged += (_, _) => Apply(e => TryInt(_height.Text, out int v) ? e with { Height = v } : e);
            _up.SelectionChanged += (_, _) => Apply(e => e with { UpElementId = ProjectForms.Selected<Guid?>(_up, null) });
            _down.SelectionChanged += (_, _) => Apply(e => e with { DownElementId = ProjectForms.Selected<Guid?>(_down, null) });
            _left.SelectionChanged += (_, _) => Apply(e => e with { LeftElementId = ProjectForms.Selected<Guid?>(_left, null) });
            _right.SelectionChanged += (_, _) => Apply(e => e with { RightElementId = ProjectForms.Selected<Guid?>(_right, null) });
            _action.TextChanged += (_, _) =>
            {
                Apply(e => e with { ActionJson = string.IsNullOrWhiteSpace(_action.Text) ? null : _action.Text });
                CheckAction();
            };
            _default.IsCheckedChanged += (_, _) =>
            {
                if (_suppress || _canvas.SelectedId is not Guid id)
                {
                    return;
                }

                if (_default.IsChecked == true)
                {
                    _canvas.DefaultId = id;
                }
                else if (_canvas.DefaultId == id)
                {
                    _canvas.DefaultId = null;
                }

                _canvas.InvalidateVisual();
                UpdateDirty();
            };
        }

        private void CheckAction()
        {
            MenuElement? selected = _canvas.Selected;
            if (selected is null)
            {
                _actionCheck.Text = string.Empty;
                return;
            }

            if (string.IsNullOrWhiteSpace(_action.Text))
            {
                _actionCheck.Text = selected.ElementKind == MenuElementKind.Button ? "A button needs an action, for example " + DefaultAction : "No action (only buttons have one).";
                _actionCheck.Foreground = selected.ElementKind == MenuElementKind.Button ? ViewParts.FailedBrush : null;
                return;
            }

            if (NavigationActionParser.TryParse(_action.Text, out NavigationAction? action, out string? error))
            {
                _actionCheck.Text = $"OK: {action!.Kind}.";
                _actionCheck.Foreground = ViewParts.OkBrush;
            }
            else
            {
                _actionCheck.Text = $"Not a valid action: {error}.";
                _actionCheck.Foreground = ViewParts.FailedBrush;
            }
        }

        private void Apply(Func<MenuElement, MenuElement> change)
        {
            if (_suppress || _canvas.Selected is not { } selected)
            {
                return;
            }

            MenuElement changed = change(selected);
            if (changed == selected)
            {
                return;
            }

            int index = _canvas.Elements.FindIndex(e => e.MenuElementId == selected.MenuElementId);
            _canvas.Elements[index] = changed;
            _canvas.InvalidateVisual();
            UpdateDirty();
        }

        private void ElementMoved(MenuElement element)
        {
            _suppress = true;
            try
            {
                _x.Text = element.X.ToString(CultureInfo.InvariantCulture);
                _y.Text = element.Y.ToString(CultureInfo.InvariantCulture);
                _width.Text = element.Width.ToString(CultureInfo.InvariantCulture);
                _height.Text = element.Height.ToString(CultureInfo.InvariantCulture);
            }
            finally
            {
                _suppress = false;
            }

            UpdateDirty();
        }

        private void FieldsChanged()
        {
            if (!_suppress)
            {
                UpdateDirty();
            }
        }

        private void UpdateDirty() => _dirty.Text = IsDirty ? "Unsaved changes" : string.Empty;

        private void FillProperties()
        {
            MenuElement? element = _canvas.Selected;
            _noSelection.IsVisible = element is null;
            _properties.IsVisible = element is not null;
            if (element is null)
            {
                return;
            }

            _suppress = true;
            try
            {
                _elementName.Text = element.ElementName;
                ProjectForms.Select(_elementKind, element.ElementKind);
                _elementLabel.Text = element.LabelText ?? string.Empty;
                _x.Text = element.X.ToString(CultureInfo.InvariantCulture);
                _y.Text = element.Y.ToString(CultureInfo.InvariantCulture);
                _width.Text = element.Width.ToString(CultureInfo.InvariantCulture);
                _height.Text = element.Height.ToString(CultureInfo.InvariantCulture);
                List<Choice<Guid?>> buttons = [new Choice<Guid?>(null, "(none)"), .. _canvas.Elements
                    .Where(e => e.ElementKind == MenuElementKind.Button && e.MenuElementId != element.MenuElementId)
                    .Select(e => new Choice<Guid?>(e.MenuElementId, e.ElementName))];
                foreach ((ComboBox combo, Guid? value) in new[] { (_up, element.UpElementId), (_down, element.DownElementId), (_left, element.LeftElementId), (_right, element.RightElementId) })
                {
                    combo.ItemsSource = buttons.ToList();
                    ProjectForms.Select(combo, value);
                    if (combo.SelectedItem is null)
                    {
                        // A link to something that is not a button on this page: show it, so saving keeps (and reports) it.
                        if (value is Guid unknown)
                        {
                            List<Choice<Guid?>> withUnknown = [.. buttons, new Choice<Guid?>(unknown, $"(not a button here: {unknown})")];
                            combo.ItemsSource = withUnknown;
                            ProjectForms.Select(combo, value);
                        }
                        else
                        {
                            combo.SelectedIndex = 0;
                        }
                    }
                }

                _action.Text = element.ActionJson ?? string.Empty;
                _default.IsChecked = _canvas.DefaultId == element.MenuElementId;
            }
            finally
            {
                _suppress = false;
            }

            CheckAction();
        }

        private async Task<bool> Run(Func<Task> action, string? done = null)
        {
            _message.Text = string.Empty;
            _message.Foreground = null;
            _issues.Children.Clear();
            try
            {
                await action();
                if (done is not null)
                {
                    _message.Text = done;
                    _shell.SetStatus(done);
                }

                return true;
            }
            catch (StudioValidationException ex)
            {
                ShowRefusal(ex.Issues);
            }
            catch (SwitchRefusedException)
            {
                // The refused changes are already listed.
            }
            catch (ConcurrencyConflictException)
            {
                try
                {
                    await LoadAsync(_design?.Menu.MenuId, _page?.Page.MenuPageId, _canvas.SelectedId);
                    _message.Text = "Someone else changed this menu since it was loaded. The latest version is shown now; make your change again.";
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _message.Text = $"Someone else changed this menu, and reloading failed: {ex.Message}";
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _message.Text = ex.Message;
            }

            return false;
        }

        private void ShowRefusal(IEnumerable<ValidationIssue> issues)
        {
            _message.Text = "The change was refused (it would add menu errors); nothing more was stored:";
            ProjectForms.FillIssues(_issues, issues);
        }

        private Task Start(Func<Task> action)
        {
            Pending = action();
            return Pending;
        }

        private Menu EditedMenu()
        {
            Menu menu = _design!.Menu;
            return menu with
            {
                MenuName = _menuName.Text ?? string.Empty,
                MenuKind = ProjectForms.Selected(_menuKind, menu.MenuKind),
            };
        }

        private MenuPage EditedPage()
        {
            MenuPage page = _page!.Page;
            return page with
            {
                PageName = _pageName.Text ?? string.Empty,
                PageNumber = TryInt(_pageNumber.Text, out int number) ? number : -1,
                BackgroundAssetId = ProjectForms.Selected<Guid?>(_pageBackground, null),
            };
        }

        private async Task LoadAsync(Guid? menuId, Guid? pageId, Guid? elementId)
        {
            _menus = [.. await _shell.Session.Menus.ListMenusAsync(_slug, CancellationToken.None)];
            _assets = await _shell.Session.Projects.ListAssetsAsync(_slug, CancellationToken.None);
            Menu? menu = _menus.FirstOrDefault(m => m.MenuId == menuId) ?? _menus.FirstOrDefault();
            _suppress = true;
            try
            {
                _menuList.ItemsSource = _menus;
                _menuList.SelectedItem = menu;
                _pageBackground.ItemsSource = new[] { new Choice<Guid?>(null, "(the menu's background)") }
                    .Concat(_assets.Where(a => a.AssetKind is AssetKind.Image or AssetKind.Video).OrderBy(a => a.DisplayName, StringComparer.OrdinalIgnoreCase).Select(a => new Choice<Guid?>(a.AssetId, a.DisplayName)))
                    .ToList();
            }
            finally
            {
                _suppress = false;
            }

            if (menu is null)
            {
                ShowDesign(null, null, null);
                _message.Text = "This project has no menus yet. Click Add menu to start one.";
                return;
            }

            MenuDesign design = await _shell.Session.Menus.GetMenuAsync(_slug, menu.MenuId.ToString(), CancellationToken.None);
            ShowDesign(design, pageId, elementId);
        }

        private void ShowDesign(MenuDesign? design, Guid? pageId, Guid? elementId)
        {
            _design = design;
            _page = design?.Pages.FirstOrDefault(p => p.Page.MenuPageId == pageId) ?? design?.Pages.FirstOrDefault();
            _suppress = true;
            try
            {
                _menuName.Text = design?.Menu.MenuName ?? string.Empty;
                if (design is not null)
                {
                    ProjectForms.Select(_menuKind, design.Menu.MenuKind);
                }

                _pageList.ItemsSource = design?.Pages.Select(p => p.Page).ToList();
                _pageList.SelectedItem = _page?.Page;
                _pageName.Text = _page?.Page.PageName ?? string.Empty;
                _pageNumber.Text = _page?.Page.PageNumber.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
                ProjectForms.Select(_pageBackground, _page?.Page.BackgroundAssetId);
                if (_pageBackground.SelectedItem is null)
                {
                    _pageBackground.SelectedIndex = 0;
                }

                _menuName.IsEnabled = _menuKind.IsEnabled = design is not null;
                _pageName.IsEnabled = _pageNumber.IsEnabled = _pageBackground.IsEnabled = _page is not null;
            }
            finally
            {
                _suppress = false;
            }

            _original = _page?.Elements.ToDictionary(e => e.MenuElementId) ?? [];
            _originalDefault = _page?.Page.DefaultElementId;
            _canvas.Elements = [.. _page?.Elements ?? []];
            _canvas.DefaultId = _originalDefault;
            _canvas.SelectedId = _canvas.Elements.Any(e => e.MenuElementId == elementId) ? elementId : null;
            ShowBackground();
            FillProperties();
            UpdateDirty();
            _canvas.InvalidateVisual();
            if (design is not null && _page is null)
            {
                _message.Text = "This menu has no pages. Click Add page.";
            }
        }

        private void ShowBackground()
        {
            Guid? assetId = ProjectForms.Selected<Guid?>(_pageBackground, null) ?? _design?.Menu.BackgroundAssetId;
            Asset? asset = _assets.FirstOrDefault(a => a.AssetId == assetId);
            _canvas.BackgroundImage = asset is null ? null : LoadBitmap(asset);
            _backgroundNote.Text = asset is null
                ? "No background: the page is shown on a dark grey frame."
                : _canvas.BackgroundImage is null
                    ? $"Background \"{asset.DisplayName}\" is not a readable PNG or JPEG here, so a dark grey frame is shown."
                    : $"Background: {asset.DisplayName}.";
            _canvas.InvalidateVisual();
        }

        private Bitmap? LoadBitmap(Asset asset)
        {
            if (_bitmaps.TryGetValue(asset.AssetId, out Bitmap? cached))
            {
                return cached;
            }

            Bitmap? bitmap = null;
            try
            {
                string extension = Path.GetExtension(asset.SourcePath ?? string.Empty).ToLowerInvariant();
                bool pictureType = asset.ContentType is "image/png" or "image/jpeg" || extension is ".png" or ".jpg" or ".jpeg";
                if (asset.Content is { Length: > 0 } bytes && pictureType)
                {
                    using MemoryStream memory = new(bytes, writable: false);
                    bitmap = new Bitmap(memory);
                }
                else if (asset.SourcePath is { Length: > 0 } path && extension is ".png" or ".jpg" or ".jpeg" && File.Exists(path))
                {
                    // Read-only: the source is opened for reading and shared, never written.
                    using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    bitmap = new Bitmap(stream);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException)
            {
                bitmap = null;
            }

            _bitmaps[asset.AssetId] = bitmap;
            return bitmap;
        }

        private async void OnMenuPicked()
        {
            if (_suppress || _menuList.SelectedItem is not Menu menu || menu.MenuId == _design?.Menu.MenuId)
            {
                return;
            }

            await Start(() => SwitchAsync(menu.MenuId, null, () => _menuList.SelectedItem = _design?.Menu is { } current ? _menus.FirstOrDefault(m => m.MenuId == current.MenuId) : null));
        }

        private async void OnPagePicked()
        {
            if (_suppress || _pageList.SelectedItem is not MenuPage page || _design is null || page.MenuPageId == _page?.Page.MenuPageId)
            {
                return;
            }

            await Start(() => SwitchAsync(_design.Menu.MenuId, page.MenuPageId, () => _pageList.SelectedItem = _page?.Page));
        }

        private async Task SwitchAsync(Guid menuId, Guid? pageId, Action revert)
        {
            bool ok = await Run(async () =>
            {
                if (!await SaveChangesAsync())
                {
                    throw new SwitchRefusedException();
                }

                await LoadAsync(menuId, pageId, null);
            });
            if (!ok)
            {
                _suppress = true;
                try
                {
                    revert();
                }
                finally
                {
                    _suppress = false;
                }
            }
        }

        /// <summary>Saves every pending change; false (with the issues shown) when something was refused.</summary>
        private async Task<bool> SaveChangesAsync()
        {
            if (_design is null || _page is null || !IsDirty)
            {
                return true;
            }

            string slug = _slug;
            int saved = 0;
            List<ValidationIssue> refused = [];
            StudioMenuService menus = _shell.Session.Menus;

            Menu editedMenu = EditedMenu();
            if (editedMenu != _design.Menu)
            {
                if (await TryAsync(refused, () => menus.UpdateMenuAsync(slug, editedMenu, CancellationToken.None)) is { } stored)
                {
                    _design = _design with { Menu = stored };
                    saved++;
                }
            }

            MenuPage editedPage = EditedPage();
            if (editedPage.PageNumber < 0)
            {
                refused.Add(ValidationIssue.Error("menu.page-number", $"page \"{editedPage.PageName}\"", "the page number must be a whole number from 0 to 254."));
            }
            else if (editedPage != _page.Page)
            {
                if (await TryAsync(refused, () => menus.UpdatePageAsync(slug, editedPage with { DefaultElementId = _page.Page.DefaultElementId }, CancellationToken.None)) is { } stored)
                {
                    _page = _page with { Page = stored };
                    saved++;
                }
            }

            foreach (MenuElement element in _canvas.Elements.ToList())
            {
                if (_original.TryGetValue(element.MenuElementId, out MenuElement? original) && original == element)
                {
                    continue;
                }

                if (await TryAsync(refused, () => menus.UpdateElementAsync(slug, element, CancellationToken.None)) is { } stored)
                {
                    _original[stored.MenuElementId] = stored;
                    int index = _canvas.Elements.FindIndex(e => e.MenuElementId == stored.MenuElementId);
                    if (index >= 0 && _canvas.Elements[index] == element)
                    {
                        _canvas.Elements[index] = stored;
                    }

                    saved++;
                }
            }

            if (_canvas.DefaultId != _originalDefault)
            {
                Guid? wanted = _canvas.DefaultId;
                if (await TryAsync(refused, () => menus.SetDefaultElementAsync(slug, _page.Page.MenuPageId, wanted, CancellationToken.None)) is { } stored)
                {
                    _originalDefault = stored.DefaultElementId;
                    _page = _page with { Page = _page.Page with { DefaultElementId = stored.DefaultElementId } };
                    saved++;
                }
            }

            UpdateDirty();
            _canvas.InvalidateVisual();
            if (refused.Count > 0)
            {
                ShowRefusal(refused);
                if (saved > 0)
                {
                    _message.Text = $"Saved {saved} change{(saved == 1 ? string.Empty : "s")}; the rest was refused (it would add menu errors):";
                }

                return false;
            }

            _message.Text = $"Saved {saved} change{(saved == 1 ? string.Empty : "s")}.";
            _shell.SetStatus($"Menu designer: {_message.Text}");
            return true;
        }

        private async Task AddMenuAsync()
        {
            if (!await SaveChangesAsync())
            {
                return;
            }

            string name = UniqueName(_menus.Select(m => m.MenuName), "Menu");
            Menu menu = await _shell.Session.Menus.AddMenuAsync(_slug, new Menu { MenuId = Guid.Empty, ProjectId = Guid.Empty, MenuName = name }, CancellationToken.None);
            MenuPage page = await _shell.Session.Menus.AddPageAsync(_slug, new MenuPage { MenuPageId = Guid.Empty, MenuId = menu.MenuId, PageNumber = 0, PageName = "Main" }, CancellationToken.None);
            await LoadAsync(menu.MenuId, page.MenuPageId, null);
            _message.Text = $"Added the menu \"{name}\" with one page.";
        }

        private async Task DeleteMenuAsync()
        {
            if (_design is not { } design)
            {
                _message.Text = "Select the menu to delete first.";
                return;
            }

            int elements = design.Pages.Sum(p => p.Elements.Count);
            if (!await _shell.ConfirmAsync("Delete menu", $"Delete the menu \"{design.Menu.MenuName}\" with its {design.Pages.Count} page(s) and {elements} element(s)?"))
            {
                return;
            }

            await Run(
                async () =>
                {
                    await _shell.Session.Menus.DeleteMenuAsync(_slug, design.Menu.MenuId, design.Menu.RowVersion, CancellationToken.None);
                    await LoadAsync(null, null, null);
                },
                $"Deleted the menu \"{design.Menu.MenuName}\".");
        }

        private async Task AddPageAsync()
        {
            if (_design is null)
            {
                _message.Text = "Add or select a menu first.";
                return;
            }

            if (!await SaveChangesAsync())
            {
                return;
            }

            int number = _design.Pages.Count == 0 ? 0 : _design.Pages.Max(p => p.Page.PageNumber) + 1;
            MenuPage page = await _shell.Session.Menus.AddPageAsync(
                _slug, new MenuPage { MenuPageId = Guid.Empty, MenuId = _design.Menu.MenuId, PageNumber = number, PageName = $"Page {number + 1}" }, CancellationToken.None);
            await LoadAsync(_design.Menu.MenuId, page.MenuPageId, null);
            _message.Text = $"Added page {number}.";
        }

        private async Task DeletePageAsync()
        {
            if (_design is null || _page is not { } page)
            {
                _message.Text = "Select the page to delete first.";
                return;
            }

            if (!await _shell.ConfirmAsync("Delete page", $"Delete page {page.Page.PageNumber} \"{page.Page.PageName}\" with its {page.Elements.Count} element(s)?"))
            {
                return;
            }

            Guid menuId = _design.Menu.MenuId;
            await Run(
                async () =>
                {
                    await _shell.Session.Menus.DeletePageAsync(_slug, page.Page.MenuPageId, CancellationToken.None);
                    await LoadAsync(menuId, null, null);
                },
                $"Deleted page {page.Page.PageNumber}.");
        }

        private async Task AddElementAsync(MenuElementKind kind)
        {
            if (_design is null || _page is null)
            {
                _message.Text = "Add or select a menu page first.";
                return;
            }

            if (!await SaveChangesAsync())
            {
                return;
            }

            string name = UniqueName(_canvas.Elements.Select(e => e.ElementName), kind == MenuElementKind.Button ? "Button" : "Text");
            Rect safe = MenuCanvasGeometry.SafeArea(MenuCanvasGeometry.TitleSafe);
            int step = (_canvas.Elements.Count % 8) * 40;
            MenuElement element = new()
            {
                MenuElementId = Guid.Empty,
                MenuPageId = _page.Page.MenuPageId,
                ElementKind = kind,
                ElementName = name,
                LabelText = name,
                X = MenuCanvasGeometry.Snap((int)safe.X + step, true),
                Y = MenuCanvasGeometry.Snap((int)safe.Y + step, true),
                Width = 320,
                Height = 72,
                ZOrder = _canvas.Elements.Count == 0 ? 0 : _canvas.Elements.Max(e => e.ZOrder) + 1,
                ActionJson = kind == MenuElementKind.Button ? DefaultAction : null,
            };
            MenuElement added = await _shell.Session.Menus.AddElementAsync(_slug, element, CancellationToken.None);
            await LoadAsync(_design.Menu.MenuId, _page.Page.MenuPageId, added.MenuElementId);
            _canvas.Select(added.MenuElementId);
            _message.Text = $"Added \"{name}\".";
        }

        private async Task DeleteElementAsync()
        {
            if (_design is null || _page is null || _canvas.Selected is not { } element)
            {
                _message.Text = "Select the element to delete first.";
                return;
            }

            if (!await _shell.ConfirmAsync("Delete element", $"Delete \"{element.ElementName}\"? Links from other buttons to it are cleared."))
            {
                return;
            }

            Guid menuId = _design.Menu.MenuId;
            Guid pageId = _page.Page.MenuPageId;
            await Run(
                async () =>
                {
                    if (!await SaveChangesAsync())
                    {
                        return;
                    }

                    await _shell.Session.Menus.DeleteElementAsync(_slug, element.MenuElementId, CancellationToken.None);
                    await LoadAsync(menuId, pageId, null);
                    _message.Text = $"Deleted \"{element.ElementName}\".";
                });
        }

        private async Task ConfirmCloseAsync(MdiWindow window)
        {
            if (await _shell.ConfirmAsync("Unsaved changes", "The menu designer has unsaved changes. Close it and drop them?"))
            {
                _closeConfirmed = true;
                await Task.Yield();
                window.Close();
            }
        }

        /// <summary>Runs one menu-service call of a save, collecting a refusal's issues instead of stopping.</summary>
        private static async Task<T?> TryAsync<T>(List<ValidationIssue> refused, Func<Task<T>> call)
            where T : class
        {
            try
            {
                return await call();
            }
            catch (StudioValidationException ex)
            {
                refused.AddRange(ex.Issues);
                return null;
            }
        }

        private static string UniqueName(IEnumerable<string> taken, string stem)
        {
            HashSet<string> names = new(taken, StringComparer.Ordinal);
            int n = 1;
            while (names.Contains($"{stem} {n}"))
            {
                n++;
            }

            return $"{stem} {n}";
        }

        /// <summary>Stops a menu or page switch after the pending changes were refused (the issues are already shown).</summary>
        private sealed class SwitchRefusedException : Exception;

    }
}
