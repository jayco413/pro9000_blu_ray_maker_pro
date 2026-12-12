using Avalonia;
using Avalonia.Controls;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>
    /// One section of the project explorer (Overview, Titles, ...): its content, its own button strip, a message line and
    /// an issue list. Every database call goes through <see cref="RunAsync"/>, which shows a refused change's issues, reloads
    /// after a "changed by someone else" conflict, and shows any other failure as a message instead of crashing.
    /// </summary>
    internal abstract class ProjectSection : UserControl
    {
        /// <summary>Initializes a new instance of the <see cref="ProjectSection"/> class.</summary>
        protected ProjectSection(IStudioShell shell, string slug, string name)
        {
            Shell = shell;
            Slug = slug;
            Name = name;
            Message = ViewParts.Hint(string.Empty, $"{name}Message");
            Issues = new StackPanel { Name = $"{name}Issues", Spacing = 2 };
        }

        /// <summary>Gets the shell.</summary>
        public IStudioShell Shell { get; }

        /// <summary>Gets the project slug.</summary>
        public string Slug { get; }

        /// <summary>Gets the message line.</summary>
        public TextBlock Message { get; }

        /// <summary>Gets the issue list (refused changes, rule warnings).</summary>
        public StackPanel Issues { get; }

        /// <summary>Gets the last load or action, so tests can wait for it.</summary>
        public Task Pending { get; private set; } = Task.CompletedTask;

        /// <summary>Reloads the section from the database.</summary>
        public Task RefreshAsync()
        {
            Pending = RunAsync(LoadAsync);
            return Pending;
        }

        /// <summary>Loads the section's data. Called through <see cref="RunAsync"/>.</summary>
        protected abstract Task LoadAsync();

        /// <summary>Lays out the section: heading, message and issues on top, the content, the strip at the bottom.</summary>
        protected void Layout(string heading, Control content, Border strip)
        {
            StackPanel top = new() { Spacing = 4, Margin = new Thickness(12, 10, 12, 6) };
            top.Children.Add(ViewParts.Heading(heading));
            top.Children.Add(Message);
            top.Children.Add(new ScrollViewer { Content = Issues, MaxHeight = 120 });
            DockPanel body = new();
            DockPanel.SetDock(top, Dock.Top);
            body.Children.Add(top);
            content.Margin = new Thickness(12, 0, 12, 10);
            body.Children.Add(content);
            Content = ViewParts.Body(body, strip);
        }

        /// <summary>
        /// Runs a database action and reports how it went. Returns true when it succeeded.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="done">The message shown (and put in the status bar) on success, or null to keep the current one.</param>
        protected async Task<bool> RunAsync(Func<Task> action, string? done = null)
        {
            ArgumentNullException.ThrowIfNull(action);
            Message.Text = string.Empty;
            Issues.Children.Clear();
            try
            {
                await action();
                if (done is not null)
                {
                    Message.Text = done;
                    Shell.SetStatus(done);
                }

                return true;
            }
            catch (StudioValidationException ex)
            {
                Message.Text = "The change was refused; nothing was stored:";
                ProjectForms.FillIssues(Issues, ex.Issues);
            }
            catch (ConcurrencyConflictException)
            {
                await ReloadAfterConflictAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Message.Text = ex.Message;
            }

            return false;
        }

        /// <summary>Runs an action started by a button, recording it in <see cref="Pending"/> for tests.</summary>
        protected Task Start(Func<Task> action)
        {
            Pending = action();
            return Pending;
        }

        private async Task ReloadAfterConflictAsync()
        {
            try
            {
                await LoadAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Message.Text = $"Someone else changed this since it was loaded, and reloading failed: {ex.Message}";
                return;
            }

            Message.Text = "Someone else changed this since it was loaded. The latest version is shown now; make your change again.";
        }
    }
}
