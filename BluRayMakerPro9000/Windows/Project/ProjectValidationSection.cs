using Avalonia;
using Avalonia.Controls;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>Validates the whole project and lists every error and warning.</summary>
    internal sealed class ProjectValidationSection : ProjectSection
    {
        private readonly StackPanel _results = new() { Name = "ValidationResults", Spacing = 3 };

        /// <summary>Initializes a new instance of the <see cref="ProjectValidationSection"/> class.</summary>
        public ProjectValidationSection(IStudioShell shell, string slug)
            : base(shell, slug, "Validation")
        {
            Layout(
                "Validation",
                new ScrollViewer { Content = _results },
                ViewParts.ButtonStrip(ViewParts.IconButton("ValidationRun", "validate", "Validate again", async (_, _) => await RefreshAsync())));
        }

        /// <summary>Gets the result rows (tests).</summary>
        public StackPanel Results => _results;

        /// <inheritdoc />
        protected override async Task LoadAsync()
        {
            _results.Children.Clear();
            Message.Text = "Validating...";
            ValidationReport report = await Shell.Session.Projects.ValidateAsync(Slug, CancellationToken.None);
            foreach (ValidationIssue issue in report.Errors.Concat(report.Warnings))
            {
                _results.Children.Add(ProjectForms.IssueRow(issue));
            }

            if (report.Issues.Count == 0)
            {
                _results.Children.Add(new TextBlock { Text = "No problems found.", Foreground = ViewParts.OkBrush, FontWeight = Avalonia.Media.FontWeight.Bold, Margin = new Thickness(0, 4) });
            }

            int errors = report.Errors.Count;
            int warnings = report.Warnings.Count;
            Message.Text = report.IsValid
                ? $"The project is valid{(warnings > 0 ? $", with {warnings} warning{(warnings == 1 ? string.Empty : "s")}" : string.Empty)}."
                : $"{errors} error{(errors == 1 ? string.Empty : "s")} and {warnings} warning{(warnings == 1 ? string.Empty : "s")}: the project cannot be built until the errors are fixed.";
            Shell.SetStatus($"Validation of {Slug}: {Message.Text}");
        }
    }
}
