using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Authoring.Simulation;
using BluRayMakerPro9000.Windows;
using BluRayMakerPro9000.Windows.Plan;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>The plan check window.</summary>
    public sealed class PlanCheckTests
    {
        [AvaloniaFact]
        public async Task AGoodPlanHasNoErrors()
        {
            using PlanTestFiles files = new();
            PlanTestShell shell = new();
            PlanCheckView view = new(shell, files.PlanPath);
            Window window = PlanTestUi.Host(view);
            await view.RunAsync();

            Assert.DoesNotContain(view.Issues, i => i.Severity == PlanIssueSeverity.Error);
            Assert.Equal(PlanCheckView.SummaryOf(view.Issues), view.Summary);
            Assert.Contains(shell.Statuses, s => s.StartsWith("Check plan: ", StringComparison.Ordinal));
            window.Close();
        }

        [AvaloniaFact]
        public async Task IssuesAreListedWithSeverityLocationAndMessage()
        {
            using PlanTestFiles files = new(BreakNeighbor);
            File.Delete(Path.Combine(files.PlanDirectory, "img", "2s.rgba"));
            PlanCheckView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);
            await view.RunAsync();

            Assert.Contains(view.Issues, i => i.Code == PlanIssueCode.MissingNeighbor && i.ButtonId == PlanTestFiles.Film);
            Assert.Contains(view.Issues, i => i.Code == PlanIssueCode.MissingImage && i.ButtonId == PlanTestFiles.Extra);
            int errors = view.Issues.Count(i => i.Severity == PlanIssueSeverity.Error);
            Assert.True(errors >= 2);
            Assert.StartsWith($"{errors} errors, ", view.Summary, StringComparison.Ordinal);

            StackPanel list = PlanTestUi.Find<StackPanel>(view, "CheckIssues");
            Assert.Equal(view.Issues.Count, list.Children.Count);
            DockPanel first = (DockPanel)list.Children[0];
            TextBlock word = (TextBlock)first.Children[0];
            Assert.Equal("ERROR", word.Text);
            Assert.Same(ViewParts.FailedBrush, word.Foreground);
            window.Close();
        }

        [AvaloniaFact]
        public async Task CheckAgainReadsThePlanAgain()
        {
            using PlanTestFiles files = new(BreakNeighbor);
            PlanCheckView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);
            await view.RunAsync();
            Assert.Contains(view.Issues, i => i.Code == PlanIssueCode.MissingNeighbor);

            AuthoringPlan fixedPlan = AuthoringPlan.Parse(File.ReadAllText(files.PlanPath));
            fixedPlan = fixedPlan with { Menus = [fixedPlan.Menus[0] with { Pages = [fixedPlan.Menus[0].Pages[0] with { Buttons = [.. fixedPlan.Menus[0].Pages[0].Buttons.Select(b => b.Id == PlanTestFiles.Film ? b with { Right = PlanTestFiles.Extra } : b)] }] }] };
            File.WriteAllText(files.PlanPath, fixedPlan.ToJson());
            await view.RunAsync();

            Assert.DoesNotContain(view.Issues, i => i.Code == PlanIssueCode.MissingNeighbor);
            window.Close();
        }

        [AvaloniaFact]
        public async Task AnUnreadablePlanIsReportedInTheSummary()
        {
            using PlanTestFiles files = new();
            File.WriteAllText(files.PlanPath, "not json");
            PlanCheckView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);
            await view.RunAsync();

            Assert.Empty(view.Issues);
            Assert.Contains("could not be read", view.Summary, StringComparison.Ordinal);
            window.Close();
        }

        [AvaloniaFact]
        public void LocationsNameMenuPageAndButton()
        {
            Assert.Equal("menu main, page 0, button 7", PlanCheckView.Location(new PlanIssue(PlanIssueSeverity.Error, PlanIssueCode.MissingImage, "m", 0, "main", 0, 7)));
            Assert.Equal("plan", PlanCheckView.Location(new PlanIssue(PlanIssueSeverity.Warning, PlanIssueCode.InvalidTopMenu, "m")));
            Assert.Equal("No issues: the plan passes every check.", PlanCheckView.SummaryOf([]));
            Assert.Equal("1 error, 0 warnings.", PlanCheckView.SummaryOf([new PlanIssue(PlanIssueSeverity.Error, PlanIssueCode.InvalidTopMenu, "m")]));
        }

        private static AuthoringPlan BreakNeighbor(AuthoringPlan plan)
        {
            PlanPage page = plan.Menus[0].Pages[0];
            PlanPage broken = page with { Buttons = [.. page.Buttons.Select(b => b.Id == PlanTestFiles.Film ? b with { Right = 99 } : b)] };
            return plan with { Menus = [plan.Menus[0] with { Pages = [broken] }] };
        }
    }
}
