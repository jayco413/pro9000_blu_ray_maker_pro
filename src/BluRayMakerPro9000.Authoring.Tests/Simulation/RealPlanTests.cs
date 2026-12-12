using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Authoring.Simulation;
using Xunit.Abstractions;

namespace BluRayMakerPro9000.Authoring.Tests.Simulation
{
    /// <summary>
    /// Checks a real production disc plan named by <c>BDMAKER_REAL_PLAN</c> (read-only): it lints without errors, and
    /// the simulated player starts at the top menu and reaches a title with OK. Disc-specific walk-throughs belong in the
    /// production's own repository.
    /// </summary>
    public sealed class RealPlanTests(ITestOutputHelper output)
    {
        private static AuthoringPlan LoadPlan() => AuthoringPlan.Parse(File.ReadAllText(RealPlanFactAttribute.PlanPath!));

        [RealPlanFact]
        public void TheTopMenuComesFirstAndOkReachesATitle()
        {
            AuthoringPlan plan = LoadPlan();
            PlanNavigator navigator = new(plan);
            navigator.Start();
            Assert.Equal(plan.Menus[plan.TopMenu].Id, navigator.State.MenuId);

            for (int i = 0; i < 3 && navigator.State.Mode != PlayerMode.Title; i++)
            {
                navigator.Press(RemoteKey.Ok);
            }

            Assert.Equal(PlayerMode.Title, navigator.State.Mode);
            Assert.NotNull(navigator.State.Playback);
        }

        [RealPlanFact]
        public void ThePlanLintsWithoutErrors()
        {
            AuthoringPlan plan = LoadPlan();

            IReadOnlyList<PlanIssue> issues = PlanValidator.Validate(plan, Path.GetDirectoryName(RealPlanFactAttribute.PlanPath));

            foreach (PlanIssue issue in issues)
            {
                output.WriteLine($"{issue.Severity} {issue.Code}: {issue.Message}");
            }

            Assert.DoesNotContain(issues, i => i.Severity == PlanIssueSeverity.Error);
        }
    }
}
