using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Threading;
using BluRayMakerPro9000.Shell;
using JayCo413.AvaloniaMdi;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>
    /// A stand-in main window for the project window tests: a host window with an MDI desktop, the real window catalog,
    /// a test database session, and scripted answers to questions (no modal dialogs in headless tests).
    /// </summary>
    internal sealed class ProjectTestShell : IStudioShell, IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="ProjectTestShell"/> class.</summary>
        public ProjectTestShell(StudioSession session, double width = 1280, double height = 800)
        {
            Session = session;
            Desktop = new MdiDesktop();
            Host = new Window { Width = width, Height = height, Content = Desktop };
            Host.Show();
            Windows = new StudioWindows(Desktop, this);
            Pump();
        }

        /// <summary>Gets the host window.</summary>
        public Window Host { get; }

        /// <summary>Gets the desktop.</summary>
        public MdiDesktop Desktop { get; }

        /// <inheritdoc />
        public StudioSession Session { get; }

        /// <inheritdoc />
        public StudioWindows Windows { get; }

        /// <inheritdoc />
        public string? CurrentProject { get; set; }

        /// <inheritdoc />
        public string? CurrentPlan { get; set; }

        /// <inheritdoc />
        public RecentItems Recent { get; } = new(null);

        /// <summary>Gets or sets the answer to every yes/no question.</summary>
        public bool ConfirmAnswer { get; set; } = true;

        /// <summary>Gets the questions asked.</summary>
        public List<string> Questions { get; } = [];

        /// <summary>Gets the alerts shown.</summary>
        public List<string> Alerts { get; } = [];

        /// <summary>Gets or sets the file the open-file picker returns.</summary>
        public string? FileToOpen { get; set; }

        /// <summary>Gets the last status message.</summary>
        public string Status { get; private set; } = string.Empty;

        /// <summary>Runs the dispatcher's pending jobs.</summary>
        public static void Pump() => Dispatcher.UIThread.RunJobs();

        /// <summary>Waits (pumping the dispatcher) until a condition holds.</summary>
        public static async Task UntilAsync(Func<bool> condition, string what, int timeoutMilliseconds = 15000)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (!condition())
            {
                if (watch.ElapsedMilliseconds > timeoutMilliseconds)
                {
                    throw new TimeoutException($"Timed out waiting for {what}.");
                }

                Pump();
                await Task.Delay(15);
            }

            Pump();
        }

        /// <inheritdoc />
        public Task OpenProjectAsync(string slug, ProjectTab tab = ProjectTab.Overview)
        {
            CurrentProject = slug;
            Windows.ProjectExplorer(slug, tab);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public void OpenPlan(string path) => CurrentPlan = path;

        /// <inheritdoc />
        public Task GoAsync(string? text) => Task.CompletedTask;

        /// <inheritdoc />
        public void SetStatus(string message) => Status = message;

        /// <inheritdoc />
        public Task<string?> PickOpenFileAsync(string title, string filterName, params string[] patterns) => Task.FromResult(FileToOpen);

        /// <inheritdoc />
        public Task<string?> PickSaveFileAsync(string title, string suggestedName, string filterName, params string[] patterns) => Task.FromResult<string?>(null);

        /// <inheritdoc />
        public Task<string?> PickFolderAsync(string title) => Task.FromResult<string?>(null);

        /// <inheritdoc />
        public Task<bool> ConfirmAsync(string title, string message)
        {
            Questions.Add(message);
            return Task.FromResult(ConfirmAnswer);
        }

        /// <inheritdoc />
        public Task AlertAsync(string title, string message)
        {
            Alerts.Add(message);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Host.Close();
            Session.Dispose();
        }
    }
}
