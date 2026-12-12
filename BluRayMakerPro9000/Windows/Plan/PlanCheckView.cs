using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using BluRayMakerPro9000.Authoring.Simulation;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>Checks a disc plan with <see cref="PlanValidator"/> and lists every issue.</summary>
    internal sealed class PlanCheckView : UserControl
    {
        private readonly IStudioShell _shell;
        private readonly string _planPath;
        private readonly StackPanel _issues = new() { Name = "CheckIssues", Spacing = 4, Margin = new Thickness(12) };
        private readonly TextBlock _summary = ViewParts.Hint("Checking...", "CheckSummary");
        private int _run;

        /// <summary>Initializes a new instance of the <see cref="PlanCheckView"/> class.</summary>
        public PlanCheckView(IStudioShell shell, string planPath)
        {
            _shell = shell;
            _planPath = planPath;
            _summary.Margin = new Thickness(12, 10, 12, 0);
            DockPanel content = new();
            DockPanel.SetDock(_summary, Dock.Top);
            content.Children.Add(_summary);
            content.Children.Add(new ScrollViewer { Content = _issues });
            Content = ViewParts.Body(
                content,
                ViewParts.ButtonStrip(ViewParts.IconButton("CheckRun", "validate", "Check again", async (_, _) => await RunAsync(), "Read the plan again and check it")));
            AttachedToVisualTree += async (_, _) => await RunAsync();
        }

        /// <summary>Gets the issues of the last check (empty before the first one or when the plan did not load).</summary>
        public IReadOnlyList<PlanIssue> Issues { get; private set; } = [];

        /// <summary>Gets the summary line.</summary>
        public string Summary => _summary.Text ?? string.Empty;

        /// <summary>Formats where an issue is: menu, page and button.</summary>
        public static string Location(PlanIssue issue)
        {
            ArgumentNullException.ThrowIfNull(issue);
            List<string> parts = [];
            if (issue.MenuId is not null || issue.MenuIndex is not null)
            {
                parts.Add($"menu {issue.MenuId ?? issue.MenuIndex?.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            }

            if (issue.PageId is int page)
            {
                parts.Add($"page {page}");
            }

            if (issue.ButtonId is int button)
            {
                parts.Add($"button {button}");
            }

            return parts.Count == 0 ? "plan" : string.Join(", ", parts);
        }

        /// <summary>Formats the summary of a check.</summary>
        public static string SummaryOf(IReadOnlyList<PlanIssue> issues)
        {
            ArgumentNullException.ThrowIfNull(issues);
            int errors = issues.Count(i => i.Severity == PlanIssueSeverity.Error);
            int warnings = issues.Count - errors;
            if (issues.Count == 0)
            {
                return "No issues: the plan passes every check.";
            }

            return $"{errors} error{(errors == 1 ? string.Empty : "s")}, {warnings} warning{(warnings == 1 ? string.Empty : "s")}.";
        }

        /// <summary>Runs the check again.</summary>
        public async Task RunAsync()
        {
            int run = ++_run;
            _issues.Children.Clear();
            Issues = [];
            _summary.Text = "Checking...";
            PlanDocument? document = PlanDocument.TryLoad(_planPath, out string? error);
            if (document is null)
            {
                _summary.Text = error ?? "The plan could not be read.";
                _summary.Foreground = ViewParts.FailedBrush;
                return;
            }

            IReadOnlyList<PlanIssue> issues;
            try
            {
                issues = await Task.Run(() => PlanValidator.Validate(document.Plan, document.Directory));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
            {
                if (run != _run)
                {
                    return;
                }

                _summary.Text = $"The check could not run: {ex.Message}";
                _summary.Foreground = ViewParts.FailedBrush;
                return;
            }

            if (run != _run)
            {
                // A newer check started while this one ran; it shows its own result.
                return;
            }

            Issues = issues;
            foreach (PlanIssue issue in Issues.OrderByDescending(i => i.Severity).ThenBy(i => i.MenuIndex ?? -1).ThenBy(i => i.PageId ?? -1).ThenBy(i => i.ButtonId ?? -1))
            {
                bool isError = issue.Severity == PlanIssueSeverity.Error;
                TextBlock where = new() { Text = Location(issue), FontWeight = FontWeight.SemiBold, Width = 210, TextTrimming = TextTrimming.CharacterEllipsis };
                ToolTip.SetTip(where, issue.Code.ToString());
                _issues.Children.Add(new DockPanel
                {
                    Children =
                    {
                        ViewParts.StatusWord(isError ? "ERROR" : "WARNING", isError ? ViewParts.FailedBrush : ViewParts.WarningBrush),
                        where,
                        new SelectableTextBlock { Text = issue.Message, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Top },
                    },
                });
            }

            _summary.Text = SummaryOf(Issues);
            _summary.Foreground = Issues.Any(i => i.Severity == PlanIssueSeverity.Error) ? ViewParts.FailedBrush
                : Issues.Count > 0 ? ViewParts.WarningBrush : ViewParts.OkBrush;
            _shell.SetStatus($"Check {StudioWindows.PlanLabel(_planPath)}: {_summary.Text}");
        }
    }
}
