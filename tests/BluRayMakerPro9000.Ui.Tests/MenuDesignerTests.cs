using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Windows.ProjectWindows;
using JayCo413.AvaloniaMdi;
using static BluRayMakerPro9000.Ui.Tests.ProjectTestUi;
using Menu = BluRayMakerPro9000.Domain.Models.Menu;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>The menu designer, driven with the headless mouse and keyboard against the loopback test database.</summary>
    public sealed class MenuDesignerTests
    {
        private static readonly CancellationToken None = CancellationToken.None;
        private readonly ProjectTestDatabase _database;

        public MenuDesignerTests(ProjectTestDatabase database)
        {
            _database = database;
        }

        private sealed record Fixture(ProjectTestShell Shell, string Slug, Menu Menu, MenuPage Page, MenuElement Play, MenuElement Extras, MdiWindow Window, MenuDesignerView View) : IDisposable
        {
            public void Dispose() => Shell.Dispose();

            public async Task<MenuElement> StoredAsync(Guid id)
            {
                MenuDesign design = await Shell.Session.Menus.GetMenuAsync(Slug, Menu.MenuId.ToString(), None);
                return design.Pages.SelectMany(p => p.Elements).Single(e => e.MenuElementId == id);
            }

            /// <summary>A plane point of the canvas as a point of the host window.</summary>
            public Point Screen(Point plane) => View.Canvas.TranslatePoint(View.Canvas.Fit.ToScreen(plane), Shell.Host)!.Value;

            public Point Center(MenuElement element) => Screen(MenuCanvasGeometry.PlaneRect(element).Center);
        }

        /// <summary>The database stores actions as jsonb, which normalizes the spacing.</summary>
        private static string? Compact(string? json) => json?.Replace(" ", string.Empty, StringComparison.Ordinal);

        private static MenuElement Button(Guid pageId, string name, int x, int y) => new()
        {
            MenuElementId = Guid.Empty,
            MenuPageId = pageId,
            ElementKind = MenuElementKind.Button,
            ElementName = name,
            LabelText = name,
            X = x,
            Y = y,
            Width = 320,
            Height = 80,
            ActionJson = MenuDesignerView.DefaultAction,
        };

        private async Task<Fixture> OpenAsync(string stem)
        {
            ProjectTestShell shell = new(_database.CreateSession(), 1400, 860);
            string slug = _database.NewSlug(stem);
            await shell.Session.Projects.CreateProjectAsync(slug, $"Test {slug}", null, None);
            StudioMenuService menus = shell.Session.Menus;
            Menu menu = await menus.AddMenuAsync(slug, new Menu { MenuId = Guid.Empty, ProjectId = Guid.Empty, MenuName = "Main" }, None);
            MenuPage page = await menus.AddPageAsync(slug, new MenuPage { MenuPageId = Guid.Empty, MenuId = menu.MenuId, PageNumber = 0, PageName = "Home" }, None);
            MenuElement play = await menus.AddElementAsync(slug, Button(page.MenuPageId, "Play", 160, 160), None);
            MenuElement extras = await menus.AddElementAsync(slug, Button(page.MenuPageId, "Extras", 160, 320), None);
            MdiWindow window = shell.Windows.MenuDesigner(slug);
            window.Maximize();
            MenuDesignerView view = Assert.IsType<MenuDesignerView>(window.Content);
            await ProjectTestShell.UntilAsync(() => view.Canvas.Elements.Count == 2 && view.Canvas.Bounds.Width > 100, "the designer to load");
            await view.Pending;
            return new Fixture(shell, slug, menu, page, play, extras, window, view);
        }

        [AvaloniaFact]
        public async Task ClickingSelectsAndDraggingMovesAnElementOnTheGridAndSaveStoresIt()
        {
            _database.RequireServer();
            using Fixture f = await OpenAsync("drag");
            Window host = f.Shell.Host;
            double scale = f.View.Canvas.Fit.Scale;
            Assert.True(scale > 0.2, $"scale {scale}");

            Point start = f.Center(f.Play);
            host.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
            host.MouseUp(start, MouseButton.Left, RawInputModifiers.None);
            ProjectTestShell.Pump();
            Assert.Equal(f.Play.MenuElementId, f.View.Canvas.SelectedId);
            Assert.Equal("Play", Find<TextBox>(f.Window, "ElementName").Text);
            Assert.False(f.View.IsDirty);

            Vector drag = new(101, 53);
            host.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
            host.MouseMove(start + (drag / 2), RawInputModifiers.LeftMouseButton);
            host.MouseMove(start + drag, RawInputModifiers.LeftMouseButton);
            host.MouseUp(start + drag, MouseButton.Left, RawInputModifiers.None);
            ProjectTestShell.Pump();

            MenuElement expected = MenuCanvasGeometry.Move(f.Play, drag.X / scale, drag.Y / scale, snap: true);
            MenuElement moved = f.View.Canvas.Selected!;
            Assert.Equal((expected.X, expected.Y), (moved.X, moved.Y));
            Assert.NotEqual((f.Play.X, f.Play.Y), (moved.X, moved.Y));
            Assert.Equal(0, moved.X % 8);
            Assert.Equal(0, moved.Y % 8);
            Assert.Equal(moved.X.ToString(System.Globalization.CultureInfo.InvariantCulture), Find<TextBox>(f.Window, "ElementX").Text);
            Assert.True(f.View.IsDirty);
            Assert.Equal((f.Play.X, f.Play.Y), ((await f.StoredAsync(f.Play.MenuElementId)).X, (await f.StoredAsync(f.Play.MenuElementId)).Y));

            Click(f.Window, "DesignerSave");
            await f.View.Pending;

            MenuElement stored = await f.StoredAsync(f.Play.MenuElementId);
            Assert.Equal((expected.X, expected.Y), (stored.X, stored.Y));
            Assert.False(f.View.IsDirty);
            Assert.Contains("Saved 1 change", f.View.Message.Text);

            // A click on the empty page clears the selection.
            Point empty = f.Screen(new Point(1500, 900));
            host.MouseDown(empty, MouseButton.Left, RawInputModifiers.None);
            host.MouseUp(empty, MouseButton.Left, RawInputModifiers.None);
            ProjectTestShell.Pump();
            Assert.Null(f.View.Canvas.SelectedId);
        }

        [AvaloniaFact]
        public async Task TheCornerHandleResizesShiftTurnsSnappingOffAndArrowKeysNudge()
        {
            _database.RequireServer();
            using Fixture f = await OpenAsync("resize");
            Window host = f.Shell.Host;
            double scale = f.View.Canvas.Fit.Scale;
            f.View.Canvas.Select(f.Extras.MenuElementId);
            ProjectTestShell.Pump();

            Point corner = f.Screen(new Point(f.Extras.X + f.Extras.Width, f.Extras.Y + f.Extras.Height));
            Vector drag = new(37, 23);
            host.MouseDown(corner, MouseButton.Left, RawInputModifiers.Shift);
            host.MouseMove(corner + drag, RawInputModifiers.LeftMouseButton | RawInputModifiers.Shift);
            host.MouseUp(corner + drag, MouseButton.Left, RawInputModifiers.Shift);
            ProjectTestShell.Pump();

            MenuElement expected = MenuCanvasGeometry.Resize(f.Extras, drag.X / scale, drag.Y / scale, snap: false);
            MenuElement resized = f.View.Canvas.Selected!;
            Assert.Equal((f.Extras.X, f.Extras.Y), (resized.X, resized.Y));
            Assert.Equal((expected.Width, expected.Height), (resized.Width, resized.Height));
            Assert.True(resized.Width > f.Extras.Width);

            host.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            host.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            host.KeyPress(Key.Down, RawInputModifiers.Shift, PhysicalKey.ArrowDown, null);
            host.KeyRelease(Key.Down, RawInputModifiers.Shift, PhysicalKey.ArrowDown, null);
            ProjectTestShell.Pump();
            Assert.Equal((f.Extras.X + 8, f.Extras.Y + 1), (f.View.Canvas.Selected!.X, f.View.Canvas.Selected!.Y));

            await f.View.SaveAsync();
            MenuElement stored = await f.StoredAsync(f.Extras.MenuElementId);
            Assert.Equal((f.Extras.X + 8, f.Extras.Y + 1, expected.Width, expected.Height), (stored.X, stored.Y, stored.Width, stored.Height));
        }

        [AvaloniaFact]
        public async Task PropertiesEditNeighboursActionAndDefaultAndRefusedEditsListTheirIssues()
        {
            _database.RequireServer();
            using Fixture f = await OpenAsync("properties");
            f.View.Canvas.Select(f.Play.MenuElementId);
            ProjectTestShell.Pump();

            Type(f.Window, "ElementAction", "{\"kind\":\"fly_away\"}");
            Assert.Contains("Not a valid action", Find<TextBlock>(f.Window, "ElementActionCheck").Text);
            Choose<Guid?>(f.Window, "NeighborDown", f.Extras.MenuElementId);
            await f.View.SaveAsync();

            Assert.NotEmpty(f.View.Issues.Children);
            Assert.Contains("refused", f.View.Message.Text);
            Assert.True(f.View.IsDirty);
            MenuElement unchanged = await f.StoredAsync(f.Play.MenuElementId);
            Assert.Equal(MenuDesignerView.DefaultAction, Compact(unchanged.ActionJson));
            Assert.Null(unchanged.DownElementId);

            string resume = "{\"kind\":\"resume\"}";
            Type(f.Window, "ElementAction", resume);
            Assert.StartsWith("OK", Find<TextBlock>(f.Window, "ElementActionCheck").Text);
            Type(f.Window, "ElementName", "Play movie");
            Find<CheckBox>(f.Window, "ElementDefault").IsChecked = true;
            Find<CheckBox>(f.Window, "ShowNavigation").IsChecked = true;
            ProjectTestShell.Pump();
            Assert.True(f.View.Canvas.ShowNavigation);
            await f.View.SaveAsync();

            Assert.Empty(f.View.Issues.Children);
            MenuElement saved = await f.StoredAsync(f.Play.MenuElementId);
            Assert.Equal(("Play movie", resume, f.Extras.MenuElementId), (saved.ElementName, Compact(saved.ActionJson), saved.DownElementId));
            MenuDesign design = await f.Shell.Session.Menus.GetMenuAsync(f.Slug, f.Menu.MenuId.ToString(), None);
            Assert.Equal(f.Play.MenuElementId, design.Pages[0].Page.DefaultElementId);
            Assert.False(f.View.IsDirty);
        }

        [AvaloniaFact]
        public async Task MenusPagesAndElementsAreAddedAndDeletedFromTheDesigner()
        {
            _database.RequireServer();
            using Fixture f = await OpenAsync("structure");

            Click(f.Window, "ElementAddButton");
            await f.View.Pending;
            Assert.Equal(3, f.View.Canvas.Elements.Count);
            Assert.Equal("Button 1", f.View.Canvas.Selected!.ElementName);

            Click(f.Window, "PageAdd");
            await f.View.Pending;
            Assert.Equal(1, f.View.CurrentPage!.PageNumber);
            Assert.Empty(f.View.Canvas.Elements);
            Type(f.Window, "PageName", "Extras page");
            Click(f.Window, "ElementAddText");
            await f.View.Pending;
            Assert.Equal(MenuElementKind.Text, Assert.Single(f.View.Canvas.Elements).ElementKind);
            MenuDesign design = await f.Shell.Session.Menus.GetMenuAsync(f.Slug, f.Menu.MenuId.ToString(), None);
            Assert.Equal(["Home", "Extras page"], design.Pages.Select(p => p.Page.PageName).ToArray());

            Click(f.Window, "ElementDelete");
            await f.View.Pending;
            Assert.Empty(f.View.Canvas.Elements);

            // Switching pages with the list loads the other page.
            f.View.PageList.SelectedItem = ((IEnumerable<MenuPage>)f.View.PageList.ItemsSource!).First();
            await ProjectTestShell.UntilAsync(() => f.View.CurrentPage?.PageNumber == 0, "page 0");
            await f.View.Pending;
            Assert.Equal(3, f.View.Canvas.Elements.Count);

            Click(f.Window, "MenuAdd");
            await f.View.Pending;
            Assert.Equal("Menu 1", f.View.CurrentMenu!.MenuName);
            Assert.Equal(2, (await f.Shell.Session.Menus.ListMenusAsync(f.Slug, None)).Count);
            Click(f.Window, "MenuDelete");
            await f.View.Pending;
            Assert.Equal("Main", Assert.Single(await f.Shell.Session.Menus.ListMenusAsync(f.Slug, None)).MenuName);
            Assert.Equal("Main", f.View.CurrentMenu!.MenuName);
        }

        [AvaloniaFact]
        public async Task ClosingWithUnsavedChangesAsksFirst()
        {
            _database.RequireServer();
            using Fixture f = await OpenAsync("closing");
            f.View.Canvas.Select(f.Play.MenuElementId);
            Type(f.Window, "ElementX", "400");
            Assert.True(f.View.IsDirty);

            f.Shell.ConfirmAnswer = false;
            f.Window.Close();
            ProjectTestShell.Pump();
            Assert.Contains($"menus:{f.Slug}", f.Shell.Windows.OpenKeys);
            Assert.Single(f.Shell.Questions);

            f.Shell.ConfirmAnswer = true;
            f.Window.Close();
            await ProjectTestShell.UntilAsync(() => !f.Shell.Windows.OpenKeys.Contains($"menus:{f.Slug}"), "the designer to close");
            Assert.Equal(160, (await f.StoredAsync(f.Play.MenuElementId)).X);
        }

        [AvaloniaFact]
        public async Task TheDesignerRendersAScreenshot()
        {
            _database.RequireServer();
            using Fixture f = await OpenAsync("screenshot");
            StudioMenuService menus = f.Shell.Session.Menus;
            MenuElement chapters = await menus.AddElementAsync(f.Slug, Button(f.Page.MenuPageId, "Chapters", 160, 480) with { UpElementId = f.Extras.MenuElementId }, None);
            await menus.AddElementAsync(f.Slug, new MenuElement
            {
                MenuElementId = Guid.Empty,
                MenuPageId = f.Page.MenuPageId,
                ElementKind = MenuElementKind.Text,
                ElementName = "Title",
                LabelText = "Sample Studio: Sample Disc",
                X = 640,
                Y = 120,
                Width = 1120,
                Height = 120,
            }, None);
            await menus.UpdateElementAsync(f.Slug, f.Play with { DownElementId = f.Extras.MenuElementId }, None);
            await menus.UpdateElementAsync(f.Slug, f.Extras with { UpElementId = f.Play.MenuElementId, DownElementId = chapters.MenuElementId }, None);
            await menus.SetDefaultElementAsync(f.Slug, f.Page.MenuPageId, f.Play.MenuElementId, None);
            await f.View.ReloadAsync();
            Find<CheckBox>(f.Window, "ShowNavigation").IsChecked = true;
            f.View.Canvas.Select(f.Extras.MenuElementId);
            ProjectTestShell.Pump();

            using Bitmap frame = f.Shell.Host.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame rendered.");
            Directory.CreateDirectory(Path.GetDirectoryName(ProjectTestFiles.ScreenshotPath)!);
            frame.Save(ProjectTestFiles.ScreenshotPath, PngBitmapEncoderOptions.Default);

            Assert.True(File.Exists(ProjectTestFiles.ScreenshotPath));
            Assert.Equal(4, f.View.Canvas.Elements.Count);
        }
    }
}
