using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using BluRayMakerPro9000.Windows;
using JayCo413.AvaloniaMdi;

namespace BluRayMakerPro9000.Shell
{
    /// <summary>
    /// Opens each kind of document window, one per key: asking for a window that is already open brings it forward
    /// instead of opening a second copy. The project windows are in <c>StudioWindows.Project.cs</c> and the disc plan
    /// windows in <c>StudioWindows.Plan.cs</c>.
    /// </summary>
    internal sealed partial class StudioWindows
    {
        private static readonly Dictionary<string, IImage> Icons = [];
        private readonly MdiDesktop _desktop;
        private readonly Dictionary<string, MdiWindow> _open = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Initializes a new instance of the <see cref="StudioWindows"/> class.</summary>
        public StudioWindows(MdiDesktop desktop, IStudioShell shell)
        {
            _desktop = desktop;
            Shell = shell;
        }

        /// <summary>Gets the shell.</summary>
        public IStudioShell Shell { get; }

        /// <summary>Gets the keys of the open windows.</summary>
        public IReadOnlyCollection<string> OpenKeys => _open.Keys;

        /// <summary>Finds the key of an open window.</summary>
        public string? KeyOf(MdiWindow window) => _open.FirstOrDefault(p => ReferenceEquals(p.Value, window)).Key;

        /// <summary>Loads a toolbar icon (the window icons reuse them).</summary>
        public static IImage Icon(string name)
        {
            if (!Icons.TryGetValue(name, out IImage? image))
            {
                using Stream stream = AssetLoader.Open(new Uri($"avares://BluRayMakerPro9000/Assets/Toolbar/{name}.png"));
                image = new Bitmap(stream);
                Icons[name] = image;
            }

            return image;
        }

        /// <summary>The start page.</summary>
        public MdiWindow Welcome() => Open("welcome", "Welcome", "help", () => new WelcomeView(Shell), new Size(580, 540));

        /// <summary>The project list.</summary>
        public MdiWindow Projects() => Open("projects", "Projects", "projects", () => new ProjectsView(Shell), new Size(720, 440));

        /// <summary>The doctor.</summary>
        public MdiWindow Doctor() => Open("doctor", "Doctor", "doctor", () => new DoctorView(Shell), new Size(760, 460));

        /// <summary>Keywords and shortcuts.</summary>
        public MdiWindow Help() => Open("help", "Keywords and Shortcuts", "help", () => new HelpView(Shell), new Size(560, 520));

        /// <summary>About the program.</summary>
        public MdiWindow About() => Open("about", "About", "help", () => new AboutView(), new Size(460, 360));

        /// <summary>Opens a window, or brings forward the one already open under the key.</summary>
        /// <param name="key">One window per key, such as <c>projects</c> or <c>preview:C:\...\disc-plan.json</c>.</param>
        /// <param name="title">The title.</param>
        /// <param name="icon">The toolbar icon name for the title bar.</param>
        /// <param name="content">Creates the content (only when the window is new).</param>
        /// <param name="size">The starting size.</param>
        public MdiWindow Open(string key, string title, string icon, Func<Control> content, Size size)
        {
            if (_open.TryGetValue(key, out MdiWindow? existing))
            {
                if (existing.WindowState == MdiWindowState.Minimized)
                {
                    existing.Restore();
                }

                existing.Activate();
                return existing;
            }

            Size desktop = _desktop.Bounds.Size;
            MdiWindow window = new()
            {
                Title = title,
                Icon = Icon(icon),
                Content = content(),
                Width = desktop.Width > 0 ? Math.Min(size.Width, desktop.Width) : size.Width,
                Height = desktop.Height > 0 ? Math.Min(size.Height, desktop.Height) : size.Height,
            };
            _open[key] = window;
            window.Closed += (_, _) =>
            {
                _open.Remove(key);
                (window.Content as IDisposable)?.Dispose();
            };
            _desktop.Show(window);
            return window;
        }
    }
}
