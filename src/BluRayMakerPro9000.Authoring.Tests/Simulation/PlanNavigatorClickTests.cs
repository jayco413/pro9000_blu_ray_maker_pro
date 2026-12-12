using BluRayMakerPro9000.Authoring.Simulation;

namespace BluRayMakerPro9000.Authoring.Tests.Simulation
{
    /// <summary>Pointer clicks on menu buttons (select, then activate).</summary>
    public sealed class PlanNavigatorClickTests
    {
        private static PlanNavigator Started()
        {
            PlanNavigator navigator = new(SamplePlans.Film());
            navigator.Start();
            return navigator;
        }

        [Fact]
        public void ClickingAButtonSelectsAndActivatesIt()
        {
            PlanNavigator navigator = Started();

            NavigationStep step = navigator.Click(2);

            Assert.False(step.IsNoOp);
            Assert.Equal("Click button 2", step.Trigger);
            Assert.Contains(step.Events, e => e.Kind == NavigationEventKind.ButtonSelected && e.ButtonId == 2);
            Assert.Contains(step.Events, e => e.Kind == NavigationEventKind.ButtonActivated && e.ButtonId == 2);
            Assert.Equal(PlayerMode.Title, step.State.Mode);
            Assert.Equal(2, step.State.Playback!.TitleNumber);
        }

        [Fact]
        public void ClickingTheSelectedButtonActivatesItLikeOk()
        {
            PlanNavigator navigator = Started();

            NavigationStep step = navigator.Click(1);

            Assert.DoesNotContain(step.Events, e => e.Kind == NavigationEventKind.ButtonSelected && e.ButtonId == 1);
            Assert.Contains(step.Events, e => e.Kind == NavigationEventKind.ButtonActivated && e.ButtonId == 1);
            Assert.Equal("film-film", step.State.MenuId);
        }

        [Fact]
        public void ClickingAButtonOfAnotherPageDoesNothing()
        {
            PlanNavigator navigator = Started();

            NavigationStep step = navigator.Click(201);

            Assert.True(step.IsNoOp);
            Assert.Contains("not on page", step.NoOpReason, StringComparison.Ordinal);
            Assert.Equal(1, step.State.SelectedButtonId);
        }

        [Fact]
        public void ClickingAHiddenOverlapGroupButtonDoesNothing()
        {
            PlanNavigator navigator = Started();
            navigator.Click(1);
            navigator.Click(203);
            Assert.Equal(2, navigator.State.PageId);

            NavigationStep step = navigator.Click(220);

            Assert.True(step.IsNoOp);
            Assert.Contains("hidden", step.NoOpReason, StringComparison.Ordinal);
        }

        [Fact]
        public void ClickingDuringATitleWithoutGraphicsDoesNothing()
        {
            PlanNavigator navigator = new(SamplePlans.Film(inFilmMenu: false));
            navigator.Start();
            navigator.Click(2);

            NavigationStep step = navigator.Click(1);

            Assert.True(step.IsNoOp);
            Assert.Equal(PlayerMode.Title, step.State.Mode);
        }

        [Fact]
        public void ClickBeforeStartThrows()
        {
            PlanNavigator navigator = new(SamplePlans.Film());

            Assert.Throws<InvalidOperationException>(() => navigator.Click(1));
        }
    }
}
