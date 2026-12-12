using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using JayCo413.AvaloniaMdi;

namespace BluRayMakerPro9000.Shell
{
    /// <summary>
    /// For GUI tests on real desktops: when <c>BDMAKER_UI_STATE</c> names a file, writes the open windows, the named
    /// controls and their on-screen rectangles to it four times a second, so a test script can aim real mouse and
    /// keyboard input and check the result. Off unless the variable is set.
    /// </summary>
    internal sealed class UiStateWriter
    {
        /// <summary>The environment variable that turns it on.</summary>
        public const string Variable = "BDMAKER_UI_STATE";

        private readonly string _path;

        private UiStateWriter(string path) => _path = path;

        /// <summary>Creates a writer when the variable is set.</summary>
        public static UiStateWriter? FromEnvironment()
        {
            string? path = Environment.GetEnvironmentVariable(Variable);
            return string.IsNullOrWhiteSpace(path) ? null : new UiStateWriter(path);
        }

        /// <summary>Starts writing.</summary>
        public void Start(MainWindow window)
        {
            DispatcherTimer.Run(() => { Write(window); return true; }, TimeSpan.FromMilliseconds(250));
        }

        private void Write(MainWindow main)
        {
            try
            {
                var windows = main.MdiDesktop.Windows.Select(w => new
                {
                    key = main.Windows.KeyOf(w),
                    title = w.Title,
                    state = w.WindowState.ToString(),
                    active = w.IsActive,
                    screen = Rect(w),
                    titleBarScreen = Rect(w.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == MdiWindow.PartTitleBar)),
                    controls = Named(w),
                });
                string json = JsonSerializer.Serialize(new
                {
                    status = main.StatusText,
                    currentProject = main.CurrentProject,
                    currentPlan = main.CurrentPlan,
                    windows,
                    controls = Named(main, stopAt: main.MdiDesktop),
                });
                File.WriteAllText(_path + ".tmp", json);
                File.Move(_path + ".tmp", _path, overwrite: true);
            }
            catch (IOException)
            {
                // The test script may be reading the file; try again next tick.
            }
        }

        private static int[]? Rect(Control? control)
        {
            if (control is null || !control.IsEffectivelyVisible || TopLevel.GetTopLevel(control) is not { } top)
            {
                return null;
            }

            double scale = top.RenderScaling;
            PixelPoint origin = control.PointToScreen(new Point(0, 0));
            return [origin.X, origin.Y, (int)(control.Bounds.Width * scale), (int)(control.Bounds.Height * scale)];
        }

        private static Dictionary<string, object?> Named(Visual root, Visual? stopAt = null)
        {
            Dictionary<string, object?> result = [];
            Stack<Visual> pending = new([root]);
            while (pending.Count > 0)
            {
                Visual visual = pending.Pop();
                if (visual is Control { Name: { Length: > 0 } name } control && !name.StartsWith("PART_", StringComparison.Ordinal) && Rect(control) is { } rect)
                {
                    result.TryAdd(name, new { rect, text = TextOf(control) });
                }

                if (ReferenceEquals(visual, stopAt))
                {
                    continue;
                }

                foreach (Visual child in visual.GetVisualChildren())
                {
                    pending.Push(child);
                }
            }

            return result;
        }

        private static string? TextOf(Control control) => control switch
        {
            TextBox box => box.Text,
            TextBlock block => block.Text,
            ContentControl { Content: string text } => text,
            ListBox list => $"{list.ItemCount} items, selected {list.SelectedIndex}",
            _ => null,
        };
    }
}
