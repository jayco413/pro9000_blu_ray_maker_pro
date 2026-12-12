using BluRayMakerPro9000.AppSupport.Credentials;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.AppSupport.Environment;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>
    /// A stand-in main window for the plan window tests: no settings (so no database and no read-only roots), scripted
    /// folder picks and confirmations, and a record of what the windows said.
    /// </summary>
    internal sealed class PlanTestShell : IStudioShell
    {
        public PlanTestShell()
        {
            Session = StudioSession.Create(
                new SystemEnvironmentReader(),
                PlatformSecretSource.Create(),
                new SystemStudioFileSystem(),
                new SystemToolRunner(),
                () => throw new InvalidOperationException("The plan window tests load no settings."));
        }

        public StudioSession Session { get; }

        public StudioWindows Windows => throw new NotSupportedException("The plan window tests have no desktop.");

        public string? CurrentProject { get; set; }

        public string? CurrentPlan { get; set; }

        public RecentItems Recent { get; } = new(null);

        /// <summary>Gets the folders the next folder picks return (null: cancelled; empty queue: cancelled).</summary>
        public Queue<string?> FolderPicks { get; } = new();

        /// <summary>Gets the answers of the next confirmations (empty queue: no).</summary>
        public Queue<bool> Answers { get; } = new();

        public List<string> FolderPrompts { get; } = [];

        public List<string> Questions { get; } = [];

        public List<string> Alerts { get; } = [];

        public List<string> Statuses { get; } = [];

        public Task OpenProjectAsync(string slug, ProjectTab tab = ProjectTab.Overview) => Task.CompletedTask;

        public void OpenPlan(string path) => CurrentPlan = path;

        public Task GoAsync(string? text) => Task.CompletedTask;

        public void SetStatus(string message) => Statuses.Add(message);

        public Task<string?> PickOpenFileAsync(string title, string filterName, params string[] patterns) => Task.FromResult<string?>(null);

        public Task<string?> PickSaveFileAsync(string title, string suggestedName, string filterName, params string[] patterns) => Task.FromResult<string?>(null);

        public Task<string?> PickFolderAsync(string title)
        {
            FolderPrompts.Add(title);
            return Task.FromResult(FolderPicks.Count > 0 ? FolderPicks.Dequeue() : null);
        }

        public Task<bool> ConfirmAsync(string title, string message)
        {
            Questions.Add($"{title}: {message}");
            return Task.FromResult(Answers.Count > 0 && Answers.Dequeue());
        }

        public Task AlertAsync(string title, string message)
        {
            Alerts.Add($"{title}: {message}");
            return Task.CompletedTask;
        }
    }
}
