using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using BluRayMakerPro9000.AppSupport.Safety;
using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>
    /// Runs the disc builder (<see cref="DiscBuilder"/>) and the in-film menu injection (<see cref="InFilmMenuInjector"/>)
    /// on a background thread with a live log. Sources are only read: the output folders may not be under a read-only
    /// media root, nor on, inside or around a folder the operation reads, and a non-empty output folder is replaced
    /// only after confirmation.
    /// </summary>
    internal sealed class PlanBuildView : UserControl, IDisposable
    {
        /// <summary>How often the log follows the running report.</summary>
        public static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

        private readonly IStudioShell _shell;
        private readonly string _planPath;
        private readonly PlanFolderMemory _memory;
        private readonly FolderRow _clips;
        private readonly FolderRow _inFilm;
        private readonly FolderRow _disc;
        private readonly TextBlock _message = ViewParts.Hint(string.Empty, "BuildMessage");
        private readonly TextBlock _guardNote = ViewParts.Hint(string.Empty, "BuildGuardNote");
        private readonly ObservableCollection<string> _log = [];
        private readonly ListBox _logList = new() { Name = "BuildLog", FontSize = 11 };
        private readonly Button _build;
        private readonly Button _inject;
        private readonly Button _cancel;
        private CancellationTokenSource? _cancellation;

        /// <summary>Initializes a new instance of the <see cref="PlanBuildView"/> class.</summary>
        public PlanBuildView(IStudioShell shell, string planPath, PlanFolderMemory memory)
        {
            _shell = shell;
            _planPath = Path.GetFullPath(planPath);
            _memory = memory;
            _clips = new FolderRow("BuildClips", "Clips folder", () => ChooseAsync("Choose the clips folder (the tsMuxeR outputs <clip>_bd, read only)", (f, folder) => f with { ClipsFolder = folder }));
            _inFilm = new FolderRow("BuildInFilm", "In-film menu clips", () => ChooseAsync("Choose the folder for the clips with the in-film menu", (f, folder) => f with { InFilmClipsFolder = folder }));
            _disc = new FolderRow("BuildDisc", "Disc folder", () => ChooseAsync("Choose the disc folder to write (BDMV and CERTIFICATE)", (f, folder) => f with { DiscFolder = folder }));
            _logList.ItemsSource = _log;
            _logList.ItemTemplate = WrappingLine.Template;
            AutomationProperties.SetName(_logList, "Build log");

            _build = ViewParts.IconButton("BuildRun", "build", "Build disc", async (_, _) => await BuildAsync(), "Write BDMV and CERTIFICATE to the disc folder");
            _inject = ViewParts.IconButton("BuildInject", "menus", "Inject in-film menu", async (_, _) => await InjectAsync(), "Copy the title clips with the always-on in-film menu added");
            _cancel = ViewParts.IconButton("BuildCancel", "validate", "Cancel", (_, _) => _cancellation?.Cancel(), "Stop the injection after the current title (a disc build cannot be stopped part way)");
            _cancel.IsEnabled = false;

            StackPanel top = new()
            {
                Margin = new Thickness(12, 10, 12, 4),
                Children =
                {
                    _clips,
                    _inFilm,
                    _disc,
                    ViewParts.Hint("Inject reads the clips folder and writes copies with the in-film menu to the in-film menu clips folder. "
                        + "Build reads the in-film menu clips when the plan has an in-film menu, else the clips folder, and replaces the disc folder."),
                    _guardNote,
                    _message,
                },
            };
            DockPanel content = new();
            DockPanel.SetDock(top, Dock.Top);
            content.Children.Add(top);
            _logList.Margin = new Thickness(12, 4, 12, 12);
            content.Children.Add(_logList);
            Content = ViewParts.Body(content, ViewParts.ButtonStrip(_build, _inject, _cancel));
            ShowFolders();
        }

        /// <summary>Gets the log lines.</summary>
        public IReadOnlyList<string> Log => _log;

        /// <summary>Gets the message line.</summary>
        public string Message => _message.Text ?? string.Empty;

        /// <summary>Gets whether an operation is running.</summary>
        public bool IsRunning => _cancellation is not null;

        /// <summary>Builds the disc.</summary>
        public async Task BuildAsync()
        {
            if (IsRunning || Load() is not PlanDocument document)
            {
                return;
            }

            PlanFolders folders = _memory.Get(_planPath);
            bool inFilm = document.Plan.InFilmMenu is not null;
            string? source = inFilm ? folders.InFilmClipsFolder : folders.ClipsFolder;
            if (source is null || !Directory.Exists(source))
            {
                Fail(inFilm
                    ? "The plan has an in-film menu: inject it first (or choose the in-film menu clips folder), then build from those clips."
                    : "Choose the clips folder first.");
                return;
            }

            if (OutputFolderRules.Check(folders.DiscFolder, Guard, source, folders.ClipsFolder, document.Directory) is string refusal)
            {
                Fail(refusal);
                return;
            }

            string disc = folders.DiscFolder!;
            if (OutputFolderRules.HasContent(disc)
                && !await _shell.ConfirmAsync("Replace the disc folder?", $"{disc} is not empty. The build deletes it and writes the new disc (it refuses if the folder holds anything but BDMV and CERTIFICATE). Continue?"))
            {
                Note("Build cancelled: the disc folder was kept.");
                return;
            }

            DiscBuilder builder = new();
            if (await RunAsync("Build", _ => builder.Build(document.Plan, document.Directory, source, disc), () => builder.Report, cancellable: false))
            {
                Note($"Disc written to {disc}: {document.Plan.Titles.Count} titles, {document.Plan.Menus.Count} menus; volume label {document.Plan.VolumeLabel}.");
            }
        }

        /// <summary>Injects the in-film menu into copies of every title clip.</summary>
        public async Task InjectAsync()
        {
            if (IsRunning || Load() is not PlanDocument document)
            {
                return;
            }

            if (document.Plan.InFilmMenu is null)
            {
                Fail("The plan has no in-film menu (no inFilmMenu section); nothing to inject.");
                return;
            }

            PlanFolders folders = _memory.Get(_planPath);
            if (folders.ClipsFolder is null || !Directory.Exists(folders.ClipsFolder))
            {
                Fail("Choose the clips folder first.");
                return;
            }

            if (OutputFolderRules.Check(folders.InFilmClipsFolder, Guard, folders.ClipsFolder, document.Directory) is string refusal)
            {
                Fail(refusal);
                return;
            }

            string output = folders.InFilmClipsFolder!;
            if (OutputFolderRules.HasContent(output)
                && !await _shell.ConfirmAsync("Replace the in-film menu clips?", $"{output} is not empty. The injection replaces the clips of each title in it. Continue?"))
            {
                Note("Injection cancelled: the folder was kept.");
                return;
            }

            InFilmMenuInjector injector = new();
            string clips = folders.ClipsFolder;
            IReadOnlyList<PlanTitle> titles = document.Plan.Titles;
            await RunAsync(
                "Injection",
                token =>
                {
                    for (int t = 0; t < titles.Count; t++)
                    {
                        if (token.IsCancellationRequested)
                        {
                            throw new OperationCanceledException($"Cancelled after {t} of {titles.Count} titles.");
                        }

                        injector.InjectAll(document.Plan, document.Directory, clips, output, [titles[t].Id], verify: true);
                    }
                },
                () => injector.Report,
                cancellable: true);
        }

        /// <inheritdoc />
        public void Dispose() => _cancellation?.Cancel();

        private ReadOnlyRootGuard? Guard => _shell.Session.Runtime?.ReadOnlyGuard;

        private PlanDocument? Load()
        {
            PlanDocument? document = PlanDocument.TryLoad(_planPath, out string? error);
            if (document is null)
            {
                Fail(error ?? "The plan could not be read.");
            }

            return document;
        }

        /// <summary>Runs an operation on a background thread, following its report; returns whether it succeeded.</summary>
        private async Task<bool> RunAsync(string what, Action<CancellationToken> work, Func<IReadOnlyList<string>> report, bool cancellable)
        {
            _cancellation = new CancellationTokenSource();
            CancellationToken token = _cancellation.Token;
            _build.IsEnabled = false;
            _inject.IsEnabled = false;
            _cancel.IsEnabled = cancellable;
            _log.Clear();
            Show($"{what} running...", null);
            _shell.SetStatus($"{what} of {StudioWindows.PlanLabel(_planPath)} running...");
            int shown = 0;
            Task task = Task.Run(() => work(token));
            try
            {
                while (!task.IsCompleted)
                {
                    await Task.WhenAny(task, Task.Delay(PollInterval));
                    shown = Follow(report(), shown);
                }

                await task;
                Follow(report(), shown);
                Show($"{what} finished.", ViewParts.OkBrush);
                return true;
            }
            catch (OperationCanceledException ex)
            {
                Follow(report(), shown);
                Show($"{what} cancelled. {ex.Message}", ViewParts.WarningBrush);
                return false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException
                or InvalidOperationException or NotSupportedException or OverflowException or ReadOnlySourceException)
            {
                Follow(report(), shown);
                _log.Add($"Error: {ex.Message}");
                Show($"{what} failed: {ex.Message}", ViewParts.FailedBrush);
                return false;
            }
            finally
            {
                _cancellation.Dispose();
                _cancellation = null;
                _build.IsEnabled = true;
                _inject.IsEnabled = true;
                _cancel.IsEnabled = false;
                _shell.SetStatus($"{StudioWindows.PlanLabel(_planPath)}: {_message.Text}");
            }
        }

        /// <summary>Adds the report lines written since the last call; returns how many are shown.</summary>
        private int Follow(IReadOnlyList<string> report, int shown)
        {
            // The worker adds lines while this reads: List<T> raises its count before it stores the item, so a line
            // that is not there yet reads as null; it is picked up on the next poll.
            int count = report.Count;
            while (shown < count && report[shown] is string line)
            {
                _log.Add(line);
                shown++;
            }

            if (_log.Count > 0)
            {
                _logList.ScrollIntoView(_log.Count - 1);
            }

            return shown;
        }

        private async Task ChooseAsync(string title, Func<PlanFolders, string, PlanFolders> change)
        {
            string? folder = await _shell.PickFolderAsync(title);
            if (folder is null)
            {
                return;
            }

            _memory.Update(_planPath, f => change(f, folder));
            ShowFolders();
        }

        private void ShowFolders()
        {
            PlanFolders folders = _memory.Get(_planPath);
            if (folders.ClipsFolder is null && PlanDocument.TryLoad(_planPath, out _) is PlanDocument document
                && ClipsFolderFinder.Find(document.Plan, document.Directory) is string found)
            {
                _memory.Update(_planPath, f => f with { ClipsFolder = found });
                folders = _memory.Get(_planPath);
            }

            _clips.Show(folders.ClipsFolder);
            _inFilm.Show(folders.InFilmClipsFolder);
            _disc.Show(folders.DiscFolder);
            _guardNote.Text = Guard is null
                ? "The studio settings are not loaded, so the read-only media roots are unknown: only the source-folder rules protect your files."
                : string.Empty;
            _guardNote.IsVisible = Guard is null;
        }

        private void Fail(string message) => Show(message, ViewParts.FailedBrush);

        private void Note(string message) => Show(message, null);

        private void Show(string message, IBrush? brush)
        {
            _message.Text = message;
            _message.Foreground = brush ?? new SolidColorBrush(Color.Parse("#FF5A6478"));
        }
    }
}
