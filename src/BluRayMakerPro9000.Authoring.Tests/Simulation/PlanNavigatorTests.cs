using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Authoring.Simulation;

namespace BluRayMakerPro9000.Authoring.Tests.Simulation
{
    /// <summary>The remote-control simulation over the compiled navigation of a synthetic plan.</summary>
    public sealed class PlanNavigatorTests
    {
        private static PlanNavigator Started(AuthoringPlan? plan = null)
        {
            PlanNavigator navigator = new(plan ?? SamplePlans.Film());
            navigator.Start();
            return navigator;
        }

        private static NavigationStep Press(PlanNavigator navigator, params RemoteKey[] keys)
        {
            NavigationStep? last = null;
            foreach (RemoteKey key in keys)
            {
                last = navigator.Press(key);
            }

            return last!;
        }

        /// <summary>Main menu -> film page.</summary>
        private static PlanNavigator OnFilmPage()
        {
            PlanNavigator navigator = Started();
            navigator.Press(RemoteKey.Ok);
            Assert.Equal("film-film", navigator.State.MenuId);
            return navigator;
        }

        [Fact]
        public void StartRunsFirstPlayAndShowsTheTopMenuWithTheFirstButton()
        {
            PlanNavigator navigator = new(SamplePlans.Film());

            NavigationStep step = navigator.Start();

            Assert.False(step.IsNoOp);
            Assert.Contains(step.Events, e => e.Kind == NavigationEventKind.MenuStarted && e.MenuIndex == 0);
            Assert.Equal(PlayerMode.Menu, step.State.Mode);
            Assert.Equal("main", step.State.MenuId);
            Assert.Equal(0, step.State.PageId);
            Assert.Equal(1, step.State.SelectedButtonId);
            Assert.Equal(1u, navigator.GetRegister(NavigationRegisters.AudioChoice));
            Assert.Equal(0u, navigator.GetRegister(NavigationRegisters.SubtitleChoice));
            Assert.Equal(NavigationRegisters.NoButton, navigator.GetRegister(NavigationRegisters.ReturnButton));
            Assert.Equal(2, navigator.VisibleButtons.Count);
            Assert.Equal(ButtonDisplayState.Selected, navigator.GetButtonState(1));
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(2));
        }

        [Fact]
        public void PressBeforeStartThrows()
        {
            PlanNavigator navigator = new(SamplePlans.Film());

            Assert.Throws<InvalidOperationException>(() => navigator.Press(RemoteKey.Ok));
        }

        [Fact]
        public void ArrowsFollowNeighborLinksAndASelfLinkDoesNotMove()
        {
            PlanNavigator navigator = Started();

            NavigationStep right = navigator.Press(RemoteKey.Right);
            NavigationStep again = navigator.Press(RemoteKey.Right);
            NavigationStep up = navigator.Press(RemoteKey.Up);

            Assert.Equal(2, right.State.SelectedButtonId);
            Assert.Contains(right.Events, e => e.Kind == NavigationEventKind.ButtonSelected && e.ButtonId == 2);
            Assert.True(again.IsNoOp);
            Assert.Contains("no Right neighbor", again.NoOpReason, StringComparison.Ordinal);
            Assert.True(up.IsNoOp);
            Assert.Equal(2, navigator.State.SelectedButtonId);
        }

        [Fact]
        public void ShowMenuWithoutButtonSelectsTheFirstButtonOfTheMenu()
        {
            PlanNavigator navigator = Started();

            NavigationStep step = navigator.Press(RemoteKey.Ok);

            Assert.Contains(step.Events, e => e.Kind == NavigationEventKind.ButtonActivated && e.ButtonId == 1);
            Assert.Equal(1, step.State.MenuIndex);
            Assert.Equal(201, step.State.SelectedButtonId);
            Assert.Equal(1u, navigator.GetRegister(NavigationRegisters.ReturnMenu));
        }

        [Fact]
        public void ShowMenuWithButtonPreselectsIt()
        {
            PlanNavigator navigator = OnFilmPage();

            NavigationStep step = Press(navigator, RemoteKey.Up, RemoteKey.Ok);

            Assert.Equal("main", step.State.MenuId);
            Assert.Equal(2, step.State.SelectedButtonId);
        }

        [Fact]
        public void PlayTitleStartsTheTitleWithDefaultStreamsAndTheEndReturnsToThePlayButton()
        {
            PlanNavigator navigator = OnFilmPage();

            NavigationStep play = navigator.Press(RemoteKey.Ok);
            NavigationStep end = navigator.EndTitle();

            Assert.Equal(PlayerMode.Title, play.State.Mode);
            PlaybackState playback = play.State.Playback!;
            Assert.Equal(1, playback.TitleNumber);
            Assert.Equal("film", playback.TitleId);
            Assert.Equal(1, playback.StartChapter);
            Assert.Equal(1, playback.AudioStream);
            Assert.Null(playback.SubtitleStream);
            Assert.Equal(SamplePlans.Idle, playback.InFilmSelectedButton);
            Assert.False(playback.InFilmHintVisible);
            Assert.NotNull(play.TitleStarted);

            Assert.Contains(end.Events, e => e.Kind == NavigationEventKind.TitleEnded && e.TitleNumber == 1);
            Assert.Equal("film-film", end.State.MenuId);
            Assert.Equal(0, end.State.PageId);
            Assert.Equal(201, end.State.SelectedButtonId);
        }

        [Fact]
        public void PlayChapterStartsAtTheChapterAndTheEndReturnsToThePageOpener()
        {
            PlanNavigator navigator = OnFilmPage();

            NavigationStep page = Press(navigator, RemoteKey.Down, RemoteKey.Ok);
            Assert.Equal(1, page.State.PageId);
            Assert.Equal(210, page.State.SelectedButtonId);
            Assert.Contains(page.Events, e => e.Kind == NavigationEventKind.PageShown && e.PageId == 1);

            NavigationStep play = Press(navigator, RemoteKey.Down, RemoteKey.Ok);
            Assert.Equal(2, play.State.Playback!.StartChapter);
            // r0 holds the start mark until the playlist ends; the title object clears it after PlayPLatMK.
            Assert.Equal(1u, navigator.GetRegister(NavigationRegisters.StartMark));

            NavigationStep end = navigator.EndTitle();
            Assert.Equal(0u, navigator.GetRegister(NavigationRegisters.StartMark));
            Assert.Equal(0, end.State.PageId);
            Assert.Equal(202, end.State.SelectedButtonId);
        }

        [Fact]
        public void ShowPageBackSelectsTheNamedButton()
        {
            PlanNavigator navigator = OnFilmPage();
            Press(navigator, RemoteKey.Down, RemoteKey.Ok);

            NavigationStep back = Press(navigator, RemoteKey.Up, RemoteKey.Ok);

            Assert.Equal(0, back.State.PageId);
            Assert.Equal(202, back.State.SelectedButtonId);
            Assert.Equal(0u, navigator.GetRegister(NavigationRegisters.ResumePage));
        }

        [Fact]
        public void SyncOptionsMarksTheStoredChoicesAndFocusesTheChosenOption()
        {
            PlanNavigator navigator = OnFilmPage();

            NavigationStep languages = Press(navigator, RemoteKey.Down, RemoteKey.Down, RemoteKey.Ok);

            Assert.Equal(2, languages.State.PageId);
            Assert.Contains(languages.Events, e => e.Kind == NavigationEventKind.ButtonActivated && e.ButtonId == 229);
            Assert.Equal(230, languages.State.SelectedButtonId);
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(221));
            Assert.Equal(ButtonDisplayState.Hidden, navigator.GetButtonState(220));
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(222));
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(225));
            Assert.Equal(ButtonDisplayState.Hidden, navigator.GetButtonState(224));
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(226));
            Assert.Equal(2u, navigator.GetRegister(NavigationRegisters.ResumePage));
            Assert.Equal(229u, navigator.GetRegister(NavigationRegisters.ResumeButton));
        }

        [Fact]
        public void SelectOptionStoresTheChoiceAndSwitchesTheIndicators()
        {
            PlanNavigator navigator = OnFilmPage();
            Press(navigator, RemoteKey.Down, RemoteKey.Down, RemoteKey.Ok);

            NavigationStep english = Press(navigator, RemoteKey.Down, RemoteKey.Ok);

            Assert.Equal(1u, navigator.GetRegister(NavigationRegisters.SubtitleChoice));
            Assert.Contains(english.Events, e => e.Kind == NavigationEventKind.RegisterChanged && e.Register == 6 && e.Value == 1);
            Assert.Contains(english.Events, e => e.Kind == NavigationEventKind.ButtonEnabled && e.ButtonId == 223);
            Assert.Equal(231, english.State.SelectedButtonId);
            Assert.Equal(231, english.State.ActivatedButtonId);
            Assert.Equal(ButtonDisplayState.Activated, navigator.GetButtonState(231));
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(223));
            Assert.Equal(ButtonDisplayState.Hidden, navigator.GetButtonState(222));
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(220));
            Assert.Equal(ButtonDisplayState.Hidden, navigator.GetButtonState(221));

            NavigationStep commentary = Press(navigator, RemoteKey.Right, RemoteKey.Ok);
            Assert.Equal(2u, navigator.GetRegister(NavigationRegisters.AudioChoice));
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(227));
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(224));
            Assert.Equal(233, commentary.State.SelectedButtonId);

            // The activated look lasts one step.
            NavigationStep down = navigator.Press(RemoteKey.Down);
            Assert.Null(down.State.ActivatedButtonId);
            Assert.Equal(234, down.State.SelectedButtonId);

            NavigationStep back = navigator.Press(RemoteKey.Ok);
            Assert.Equal(0, back.State.PageId);
            Assert.Equal(203, back.State.SelectedButtonId);

            NavigationStep play = Press(navigator, RemoteKey.Up, RemoteKey.Up, RemoteKey.Ok);
            Assert.Equal(2, play.State.Playback!.AudioStream);
            Assert.Equal(1, play.State.Playback.SubtitleStream);
        }

        [Fact]
        public void ReenteringTheOptionsPageFocusesTheStoredChoice()
        {
            PlanNavigator navigator = OnFilmPage();
            Press(navigator, RemoteKey.Down, RemoteKey.Down, RemoteKey.Ok, RemoteKey.Down, RemoteKey.Ok, RemoteKey.Down, RemoteKey.Ok);

            NavigationStep again = Press(navigator, RemoteKey.Ok);

            Assert.Equal(2, again.State.PageId);
            Assert.Equal(231, again.State.SelectedButtonId);
            Assert.Equal(ButtonDisplayState.Selected, navigator.GetButtonState(231));
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(223));
            Assert.Equal(ButtonDisplayState.Hidden, navigator.GetButtonState(221));
        }

        [Fact]
        public void RestorePageBringsTheStoredPageBackAfterTheMenuClipLoops()
        {
            PlanNavigator navigator = OnFilmPage();
            Press(navigator, RemoteKey.Down, RemoteKey.Down, RemoteKey.Ok, RemoteKey.Down, RemoteKey.Ok);

            NavigationStep loop = navigator.LoopMenuClip();

            Assert.Equal(NavigationEventKind.MenuLooped, loop.Events[0].Kind);
            Assert.Contains(loop.Events, e => e.Kind == NavigationEventKind.MenuStarted);
            Assert.Contains(loop.Events, e => e.Kind == NavigationEventKind.ButtonActivated && e.ButtonId == 209);
            Assert.Contains(loop.Events, e => e.Kind == NavigationEventKind.ButtonActivated && e.ButtonId == 229);
            Assert.Equal(2, loop.State.PageId);
            Assert.Equal(231, loop.State.SelectedButtonId);
            Assert.Equal(ButtonDisplayState.Normal, navigator.GetButtonState(223));
        }

        [Fact]
        public void ALoopOnPageZeroKeepsTheSelection()
        {
            PlanNavigator navigator = OnFilmPage();
            navigator.Press(RemoteKey.Down);

            NavigationStep loop = navigator.LoopMenuClip();

            Assert.Equal(0, loop.State.PageId);
            Assert.Equal(202, loop.State.SelectedButtonId);
            Assert.DoesNotContain(loop.Events, e => e.Kind == NavigationEventKind.ButtonActivated);
        }

        [Fact]
        public void AStillMenuNeverLoops()
        {
            PlanNavigator navigator = Started();

            NavigationStep loop = navigator.LoopMenuClip();

            Assert.True(loop.IsNoOp);
            Assert.Contains("still", loop.NoOpReason, StringComparison.Ordinal);
        }

        [Fact]
        public void TheTopMenuKeyLeavesTheTitleForTheTopMenu()
        {
            PlanNavigator navigator = OnFilmPage();
            navigator.Press(RemoteKey.Ok);

            NavigationStep step = navigator.Press(RemoteKey.TopMenu);

            Assert.Contains(step.Events, e => e.Kind == NavigationEventKind.TitleLeft);
            Assert.Equal("main", step.State.MenuId);

            // r3 still names the film page's Play button, which the main menu lacks: the first button is selected.
            Assert.Equal(1, step.State.SelectedButtonId);
            Assert.Equal(201u, navigator.GetRegister(NavigationRegisters.ReturnButton));
        }

        [Fact]
        public void TheTopMenuKeyWorksInAMenuToo()
        {
            PlanNavigator navigator = OnFilmPage();

            NavigationStep step = navigator.Press(RemoteKey.TopMenu);

            Assert.Equal("main", step.State.MenuId);
        }

        [Fact]
        public void TheInFilmMenuShowsTheHintOnAnyArrowAndOkReturnsLikeTheTitleEnd()
        {
            PlanNavigator navigator = OnFilmPage();
            Press(navigator, RemoteKey.Down, RemoteKey.Ok);
            navigator.Press(RemoteKey.Down);
            navigator.Press(RemoteKey.Ok);

            NavigationStep okOnIdle = navigator.Press(RemoteKey.Ok);
            Assert.Equal(PlayerMode.Title, okOnIdle.State.Mode);
            Assert.False(okOnIdle.State.Playback!.InFilmHintVisible);

            NavigationStep right = navigator.Press(RemoteKey.Right);
            Assert.True(right.State.Playback!.InFilmHintVisible);
            Assert.Equal(SamplePlans.InFilmMenu, right.State.Playback.InFilmSelectedButton);
            Assert.Equal(ButtonDisplayState.Selected, navigator.GetButtonState(SamplePlans.InFilmMenu));

            NavigationStep left = navigator.Press(RemoteKey.Left);
            Assert.False(left.State.Playback!.InFilmHintVisible);

            navigator.Press(RemoteKey.Up);
            NavigationStep ok = navigator.Press(RemoteKey.Ok);

            Assert.Contains(ok.Events, e => e.Kind == NavigationEventKind.TitleLeft);
            Assert.DoesNotContain(ok.Events, e => e.Kind == NavigationEventKind.TitleEnded);
            Assert.Equal("film-film", ok.State.MenuId);
            Assert.Equal(0, ok.State.PageId);
            Assert.Equal(202, ok.State.SelectedButtonId);
        }

        [Fact]
        public void TheInFilmMenuKeepsTheStreamChoices()
        {
            PlanNavigator navigator = OnFilmPage();
            Press(navigator, RemoteKey.Down, RemoteKey.Down, RemoteKey.Ok, RemoteKey.Down, RemoteKey.Ok, RemoteKey.Down, RemoteKey.Ok, RemoteKey.Up, RemoteKey.Up);
            NavigationStep play = navigator.Press(RemoteKey.Ok);
            Assert.Equal(1, play.State.Playback!.SubtitleStream);

            NavigationStep hint = navigator.Press(RemoteKey.Down);

            Assert.Equal(1, hint.State.Playback!.SubtitleStream);
            Assert.Equal(1, hint.State.Playback.AudioStream);
        }

        [Fact]
        public void AnExtraWithoutSubtitlesPlaysWithSubtitlesOffAndReturnsToItsPageOpener()
        {
            PlanNavigator navigator = OnFilmPage();
            Press(navigator, RemoteKey.Down, RemoteKey.Down, RemoteKey.Ok, RemoteKey.Down, RemoteKey.Ok, RemoteKey.Down, RemoteKey.Ok);
            Press(navigator, RemoteKey.Down, RemoteKey.Ok);

            NavigationStep play = navigator.Press(RemoteKey.Ok);
            NavigationStep end = navigator.EndTitle();

            Assert.Equal(2, play.State.Playback!.TitleNumber);
            Assert.Equal(1, play.State.Playback.AudioStream);
            Assert.Null(play.State.Playback.SubtitleStream);
            Assert.Equal(0, end.State.PageId);
            Assert.Equal(204, end.State.SelectedButtonId);
        }

        [Fact]
        public void ADirectPlayTitleFromTheMainMenuReturnsToTheMainMenu()
        {
            PlanNavigator navigator = Started();

            NavigationStep play = Press(navigator, RemoteKey.Right, RemoteKey.Ok);
            NavigationStep end = navigator.EndTitle();

            Assert.Equal(2, play.State.Playback!.TitleNumber);
            Assert.Equal("main", end.State.MenuId);
            Assert.Equal(2, end.State.SelectedButtonId);
        }

        [Fact]
        public void PopUpAndBackDoNothing()
        {
            PlanNavigator navigator = OnFilmPage();
            navigator.Press(RemoteKey.Ok);

            NavigationStep popUp = navigator.Press(RemoteKey.PopUpMenu);
            NavigationStep back = navigator.Press(RemoteKey.Back);

            Assert.True(popUp.IsNoOp);
            Assert.Contains("pop-up", popUp.NoOpReason, StringComparison.Ordinal);
            Assert.True(back.IsNoOp);
            Assert.Equal(PlayerMode.Title, back.State.Mode);
        }

        [Fact]
        public void WithoutAnInFilmMenuArrowsDoNothingDuringATitle()
        {
            PlanNavigator navigator = Started(SamplePlans.Film(inFilmMenu: false));
            Press(navigator, RemoteKey.Ok, RemoteKey.Ok);

            NavigationStep step = navigator.Press(RemoteKey.Right);

            Assert.True(step.IsNoOp);
            Assert.Null(step.State.Playback!.InFilmSelectedButton);
            Assert.Contains("no in-film menu", step.NoOpReason, StringComparison.Ordinal);
        }

        [Fact]
        public void EndTitleOutsideATitleIsANoOp()
        {
            PlanNavigator navigator = Started();

            NavigationStep step = navigator.EndTitle();

            Assert.True(step.IsNoOp);
            Assert.Equal("No title is playing.", step.NoOpReason);
        }

        [Fact]
        public void ANeighborMissingFromThePageDoesNotMove()
        {
            AuthoringPlan plan = SamplePlans.Film();
            PlanMenu main = plan.Menus[0];
            PlanPage page = main.Pages[0] with { Buttons = [main.Pages[0].Buttons[0] with { Down = 999 }, main.Pages[0].Buttons[1]] };
            plan = plan with { Menus = [main with { Pages = [page] }, plan.Menus[1]] };
            PlanNavigator navigator = Started(plan);

            NavigationStep step = navigator.Press(RemoteKey.Down);

            Assert.True(step.IsNoOp);
            Assert.Contains("999", step.NoOpReason, StringComparison.Ordinal);
        }

        [Fact]
        public void StepCompletedIsRaisedForEveryStep()
        {
            PlanNavigator navigator = new(SamplePlans.Film());
            List<NavigationStep> steps = [];
            navigator.StepCompleted += (_, step) => steps.Add(step);

            navigator.Start();
            navigator.Press(RemoteKey.Right);
            navigator.Press(RemoteKey.Right);

            Assert.Equal(new[] { "Start", "Press Right", "Press Right" }, steps.Select(s => s.Trigger));
        }

        [Fact]
        public void APlanThatDoesNotCompileIsRejectedWithTheReason()
        {
            AuthoringPlan plan = SamplePlans.Film();
            PlanMenu main = plan.Menus[0];
            PlanPage page = main.Pages[0] with { Buttons = [main.Pages[0].Buttons[0] with { Action = new PlanAction("playTitle", Title: 9) }, main.Pages[0].Buttons[1]] };
            plan = plan with { Menus = [main with { Pages = [page] }, plan.Menus[1]] };

            InvalidDataException error = Assert.Throws<InvalidDataException>(() => new PlanNavigator(plan));

            Assert.Contains("title 9", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void StartAgainRestartsTheDisc()
        {
            PlanNavigator navigator = OnFilmPage();
            navigator.Press(RemoteKey.Ok);

            NavigationStep step = navigator.Start();

            Assert.Equal("main", step.State.MenuId);
            Assert.Equal(1, step.State.SelectedButtonId);
        }
    }
}
