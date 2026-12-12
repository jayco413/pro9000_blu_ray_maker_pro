using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Authoring.Simulation;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>
    /// The remote-control preview of a disc plan: the menu as a player draws it, an on-screen remote (and the keyboard),
    /// clickable menu buttons, a log of what each key did and the player's state. It runs <see cref="PlanNavigator"/>,
    /// the same navigation the disc builder compiles; files are only read.
    /// </summary>
    internal sealed class PlanPreviewView : UserControl, IDisposable
    {
        /// <summary>Most log lines kept.</summary>
        public const int MaxLogLines = 2000;

        private static readonly IBrush RemoteKeyBrush = new SolidColorBrush(Color.Parse("#FF59606C"));
        private readonly IStudioShell _shell;
        private readonly string _planPath;
        private readonly MenuScreen _screen = new();
        private readonly TextBlock _where = new() { Name = "PreviewWhere", TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
        private readonly SelectableTextBlock _registers = new() { Name = "PreviewRegisters", TextWrapping = TextWrapping.Wrap, FontSize = 11 };
        private readonly ObservableCollection<string> _log = [];
        private readonly ListBox _logList = new() { Name = "PreviewLog", FontSize = 11 };
        private PlanBitmaps? _bitmaps;
        private PlanNavigator? _navigator;
        private string? _error;

        /// <summary>Initializes a new instance of the <see cref="PlanPreviewView"/> class.</summary>
        /// <param name="shell">The main window.</param>
        /// <param name="planPath">The plan file.</param>
        public PlanPreviewView(IStudioShell shell, string planPath)
        {
            _shell = shell;
            _planPath = planPath;
            Focusable = true;
            _logList.ItemsSource = _log;
            _logList.ItemTemplate = WrappingLine.Template;
            AutomationProperties.SetName(_logList, "Navigation log");
            _screen.PlaneClicked += (_, point) => ClickAt(point);
            AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
            AttachedToVisualTree += (_, _) => Focus();
            Load();
        }

        /// <summary>Gets the navigator, or null when the plan did not load.</summary>
        public PlanNavigator? Navigator => _navigator;

        /// <summary>Gets why the plan could not be previewed, or null.</summary>
        public string? Error => _error;

        /// <summary>Gets the screen.</summary>
        public MenuScreen Screen => _screen;

        /// <summary>Gets the log lines, oldest first.</summary>
        public IReadOnlyList<string> Log => _log;

        /// <summary>Presses a remote key.</summary>
        public void Press(RemoteKey key) => Run(n => n.Press(key));

        /// <summary>Simulates the playing title reaching its end.</summary>
        public void EndTitle() => Run(n => n.EndTitle());

        /// <summary>Simulates the menu clip reaching its end.</summary>
        public void LoopMenuClip() => Run(n => n.LoopMenuClip());

        /// <summary>Inserts the disc again.</summary>
        public void Restart() => Run(n => n.Start());

        /// <summary>Clicks the plane at a point (plane coordinates): the top clickable button there is selected and activated.</summary>
        /// <returns>The button clicked, or null when no clickable button is there.</returns>
        public int? ClickAt(Point point)
        {
            Focus();
            ScreenButton? hit = _screen.Frame.Buttons.LastOrDefault(b => b.Clickable && b.Area.Contains(point));
            if (hit is null)
            {
                return null;
            }

            Run(n => n.Click(hit.Id));
            return hit.Id;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            // The screen must not draw the bitmaps after they are disposed.
            _screen.Show(ScreenFrame.Empty);
            _bitmaps?.Dispose();
            _bitmaps = null;
        }

        private void Load()
        {
            _screen.Show(ScreenFrame.Empty);
            _bitmaps?.Dispose();
            _bitmaps = null;
            _navigator = null;
            _error = null;
            _log.Clear();
            PlanDocument? document = PlanDocument.TryLoad(_planPath, out string? error);
            if (document is not null)
            {
                try
                {
                    _navigator = new PlanNavigator(document.Plan);
                    _bitmaps = new PlanBitmaps(document.Directory);
                }
                catch (InvalidDataException ex)
                {
                    error = ex.Message;
                }
            }

            if (_navigator is null)
            {
                _error = error ?? "The plan could not be previewed.";
                Content = ErrorBody(_error);
                _shell.SetStatus($"Preview: {_error}");
                return;
            }

            Content = Layout();
            Restart();
        }

        private Control ErrorBody(string message)
        {
            StackPanel panel = new()
            {
                Margin = new Thickness(16),
                Spacing = 8,
                Children =
                {
                    ViewParts.Heading("This plan cannot be previewed"),
                    new SelectableTextBlock { Name = "PreviewError", Text = message, TextWrapping = TextWrapping.Wrap, Foreground = ViewParts.FailedBrush },
                    ViewParts.Hint("Fix the plan file, then click Reload."),
                },
            };
            return ViewParts.Body(panel, ViewParts.ButtonStrip(ViewParts.IconButton("PreviewReload", "open-plan", "Reload", (_, _) => Load(), "Read the plan file again")));
        }

        private Control Layout()
        {
            DockPanel left = new() { Margin = new Thickness(8) };
            _where.Margin = new Thickness(0, 0, 0, 6);
            DockPanel.SetDock(_where, Dock.Top);
            left.Children.Add(_where);
            left.Children.Add(_screen);

            DockPanel right = new() { Width = 300, Margin = new Thickness(0, 8, 8, 8) };
            Control remote = Remote();
            DockPanel.SetDock(remote, Dock.Top);
            right.Children.Add(remote);
            Expander registers = new() { Header = "Registers", Content = _registers, Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch };
            DockPanel.SetDock(registers, Dock.Top);
            right.Children.Add(registers);
            TextBlock logHeading = new() { Text = "What happened (newest at the bottom)", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 2) };
            DockPanel.SetDock(logHeading, Dock.Top);
            right.Children.Add(logHeading);
            right.Children.Add(_logList);

            DockPanel body = new();
            DockPanel.SetDock(right, Dock.Right);
            body.Children.Add(right);
            body.Children.Add(left);
            return ViewParts.Body(
                body,
                ViewParts.ButtonStrip(
                    ViewParts.IconButton("PreviewRestart", "preview", "Restart", (_, _) => Restart(), "Insert the disc again (First Play)"),
                    ViewParts.IconButton("PreviewReload", "open-plan", "Reload plan", (_, _) => Load(), "Read the plan file again"),
                    ViewParts.IconButton("PreviewClearLog", "validate", "Clear log", (_, _) => _log.Clear())));
        }

        private Control Remote()
        {
            Grid arrows = new()
            {
                ColumnDefinitions = new ColumnDefinitions("*,*,*"),
                RowDefinitions = new RowDefinitions("Auto,Auto,Auto"),
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            Place(arrows, RemoteButton("RemoteUp", "Up", "Up arrow", () => Press(RemoteKey.Up)), 0, 1);
            Place(arrows, RemoteButton("RemoteLeft", "Left", "Left arrow", () => Press(RemoteKey.Left)), 1, 0);
            Place(arrows, RemoteButton("RemoteOk", "OK", "OK (Enter)", () => Press(RemoteKey.Ok)), 1, 1);
            Place(arrows, RemoteButton("RemoteRight", "Right", "Right arrow", () => Press(RemoteKey.Right)), 1, 2);
            Place(arrows, RemoteButton("RemoteDown", "Down", "Down arrow", () => Press(RemoteKey.Down)), 2, 1);

            WrapPanel keys = new() { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
            keys.Children.Add(RemoteButton("RemoteTopMenu", "Top Menu", "Top Menu (Home key)", () => Press(RemoteKey.TopMenu)));
            keys.Children.Add(RemoteButton("RemotePopUp", "Pop-up", "Pop-up Menu", () => Press(RemoteKey.PopUpMenu)));
            keys.Children.Add(RemoteButton("RemoteBack", "Back", "Back / Return (Escape key)", () => Press(RemoteKey.Back)));

            WrapPanel playback = new() { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
            playback.Children.Add(RemoteButton("RemoteEndTitle", "End title", "The playing title reaches its end", EndTitle));
            playback.Children.Add(RemoteButton("RemoteLoopMenu", "Loop menu clip", "The menu clip reaches its end and loops", LoopMenuClip));

            Border remote = new()
            {
                Background = new SolidColorBrush(Color.Parse("#FF2B2F36")),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8),
                Child = new StackPanel { Children = { arrows, keys, playback } },
            };
            return remote;
        }

        private static void Place(Grid grid, Control control, int row, int column)
        {
            Grid.SetRow(control, row);
            Grid.SetColumn(control, column);
            grid.Children.Add(control);
        }

        private static Button RemoteButton(string name, string label, string tip, Action press)
        {
            Button button = new()
            {
                Name = name,
                Content = label,
                MinWidth = 64,
                Margin = new Thickness(2),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Focusable = false,
                Background = RemoteKeyBrush,
                Foreground = Brushes.White,
            };
            AutomationProperties.SetName(button, label);
            ToolTip.SetTip(button, tip);
            button.Click += (_, _) => press();
            return button;
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (_navigator is null || e.KeyModifiers != KeyModifiers.None)
            {
                return;
            }

            RemoteKey? key = e.Key switch
            {
                Key.Up => RemoteKey.Up,
                Key.Down => RemoteKey.Down,
                Key.Left => RemoteKey.Left,
                Key.Right => RemoteKey.Right,
                Key.Enter => RemoteKey.Ok,
                Key.Escape => RemoteKey.Back,
                Key.Home => RemoteKey.TopMenu,
                _ => null,
            };
            if (key is RemoteKey pressed)
            {
                Press(pressed);
                e.Handled = true;
            }
        }

        private void Run(Func<PlanNavigator, NavigationStep> action)
        {
            if (_navigator is null)
            {
                return;
            }

            try
            {
                AddLog(PreviewText.StepLines(action(_navigator)));
            }
            catch (InvalidOperationException ex)
            {
                // An endless loop in the plan's navigation, or a key before Start: show it, keep the window usable.
                AddLog([$"Error: {ex.Message}"]);
                _shell.SetStatus($"Preview: {ex.Message}");
            }

            Refresh();
        }

        private void AddLog(IEnumerable<string> lines)
        {
            foreach (string line in lines)
            {
                _log.Add(line);
            }

            while (_log.Count > MaxLogLines)
            {
                _log.RemoveAt(0);
            }

            if (_log.Count > 0)
            {
                _logList.ScrollIntoView(_log.Count - 1);
            }
        }

        private void Refresh()
        {
            if (_navigator is null || _bitmaps is null)
            {
                return;
            }

            _screen.Show(BuildFrame(_navigator, _bitmaps));
            AddLog(_bitmaps.TakeProblems().Select(p => $"Image problem: {p}"));
            _where.Text = PreviewText.Where(_navigator);
            _registers.Text = PreviewText.Registers(_navigator);
        }

        private static ScreenFrame BuildFrame(PlanNavigator navigator, PlanBitmaps bitmaps)
        {
            NavigatorSnapshot state = navigator.State;
            if (state.Mode == PlayerMode.Menu && navigator.CurrentMenu is PlanMenu menu)
            {
                List<ScreenButton> buttons = [];
                foreach (PlanButton button in navigator.VisibleButtons)
                {
                    ButtonImageState? image = navigator.GetButtonState(button.Id) switch
                    {
                        ButtonDisplayState.Normal => ButtonImageState.Normal,
                        ButtonDisplayState.Selected => ButtonImageState.Selected,
                        ButtonDisplayState.Activated => ButtonImageState.Activated,
                        _ => null,
                    };
                    if (image is ButtonImageState drawn)
                    {
                        bool clickable = !button.AutoAction && !string.Equals(button.Action.Type, "none", StringComparison.Ordinal);
                        buttons.Add(new ScreenButton(button.Id, button.Name, new Rect(button.X, button.Y, button.Width, button.Height), bitmaps.Button(button, drawn), clickable));
                    }
                }

                return new ScreenFrame(bitmaps.Background(menu.Id), buttons, null, null);
            }

            if (state.Mode == PlayerMode.Title && state.Playback is PlaybackState playback)
            {
                (IImage, Rect)? hint = null;
                if (playback.InFilmHintVisible && HintFor(navigator.Plan) is PlanHint planHint && bitmaps.Hint(planHint) is IImage image)
                {
                    double sx = MenuScreen.PlaneWidth / planHint.PlaneWidth;
                    double sy = MenuScreen.PlaneHeight / planHint.PlaneHeight;
                    hint = (image, new Rect(planHint.X * sx, planHint.Y * sy, planHint.Width * sx, planHint.Height * sy));
                }

                return new ScreenFrame(null, [], PreviewText.PlayingCard(playback), hint);
            }

            return new ScreenFrame(null, [], state.Mode == PlayerMode.Stopped ? "The player is stopped. Press Top Menu." : "Not started.", null);
        }

        /// <summary>The hint for a full-HD 16:9 title (the preview's plane), else the first one.</summary>
        private static PlanHint? HintFor(AuthoringPlan plan)
        {
            IReadOnlyList<PlanHint> hints = plan.InFilmMenu?.Hints ?? [];
            return hints.FirstOrDefault(h => h.PlaneWidth == 1920 && h.PlaneHeight == 1080) ?? hints.FirstOrDefault();
        }
    }
}
