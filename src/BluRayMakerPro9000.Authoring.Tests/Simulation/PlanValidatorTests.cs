using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Authoring.Simulation;

namespace BluRayMakerPro9000.Authoring.Tests.Simulation
{
    /// <summary>The plan lint.</summary>
    public sealed class PlanValidatorTests
    {
        private static AuthoringPlan WithFilmPage(int pageIndex, Func<IReadOnlyList<PlanButton>, IReadOnlyList<PlanButton>> change)
        {
            AuthoringPlan plan = SamplePlans.Film();
            PlanMenu film = plan.Menus[1];
            List<PlanPage> pages = film.Pages.ToList();
            pages[pageIndex] = pages[pageIndex] with { Buttons = change(pages[pageIndex].Buttons) };
            return plan with { Menus = [plan.Menus[0], film with { Pages = pages }] };
        }

        private static IReadOnlyList<PlanButton> Replace(IReadOnlyList<PlanButton> buttons, int id, Func<PlanButton, PlanButton> change)
            => buttons.Select(b => b.Id == id ? change(b) : b).ToList();

        [Fact]
        public void TheSamplePlanIsClean()
        {
            Assert.Empty(PlanValidator.Validate(SamplePlans.Film()));
        }

        [Fact]
        public void ANeighborNotOnThePageIsAnError()
        {
            AuthoringPlan plan = WithFilmPage(0, bs => Replace(bs, 202, b => b with { Down = 240 }));

            PlanIssue issue = Assert.Single(PlanValidator.Validate(plan), i => i.Code == PlanIssueCode.MissingNeighbor);

            Assert.Equal(PlanIssueSeverity.Error, issue.Severity);
            Assert.Equal(202, issue.ButtonId);
            Assert.Equal("film-film", issue.MenuId);
            Assert.Contains("down neighbor 240", issue.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void AButtonNoArrowLeadsToIsUnreachable()
        {
            // Main Menu (205) is only reached from Extras (204) and Play (201); cut both links.
            AuthoringPlan plan = WithFilmPage(0, bs => Replace(Replace(bs, 204, b => b with { Down = 201 }), 201, b => b with { Up = 204 }));

            PlanIssue issue = Assert.Single(PlanValidator.Validate(plan), i => i.Code == PlanIssueCode.UnreachableButton);

            Assert.Equal(205, issue.ButtonId);
            Assert.Equal(PlanIssueSeverity.Warning, issue.Severity);
        }

        [Fact]
        public void LabelsAndAutoActionButtonsAreNeverUnreachable()
        {
            IReadOnlyList<PlanIssue> issues = PlanValidator.Validate(SamplePlans.Film());

            Assert.DoesNotContain(issues, i => i.ButtonId is 206 or 209 or 229 or 220);
        }

        [Theory]
        [InlineData("showMenu", PlanIssueCode.MissingMenu)]
        [InlineData("showPage", PlanIssueCode.MissingPage)]
        [InlineData("playTitle", PlanIssueCode.MissingTitle)]
        [InlineData("playChapter", PlanIssueCode.MissingChapter)]
        public void ActionsNamingMissingTargetsAreErrors(string type, PlanIssueCode code)
        {
            PlanAction action = type switch
            {
                "showMenu" => new PlanAction("showMenu", Menu: 7),
                "showPage" => new PlanAction("showPage", Page: 9, Button: 201),
                "playTitle" => new PlanAction("playTitle", Title: 3),
                _ => new PlanAction("playChapter", Title: 1, Chapter: 4),
            };
            AuthoringPlan plan = WithFilmPage(0, bs => Replace(bs, 201, b => b with { Action = action }));

            PlanIssue issue = Assert.Single(PlanValidator.Validate(plan), i => i.Code == code);

            Assert.Equal(PlanIssueSeverity.Error, issue.Severity);
            Assert.Equal(201, issue.ButtonId);
        }

        [Fact]
        public void ActionButtonsMustBeWhereTheCommandsActOnThem()
        {
            AuthoringPlan plan = WithFilmPage(2, bs => Replace(Replace(bs, 230, b => b with { Action = b.Action with { On = 201 } }),
                229, b => b with { Action = b.Action with { Fallback = 999 } }));

            IReadOnlyList<PlanIssue> issues = PlanValidator.Validate(plan).Where(i => i.Code == PlanIssueCode.MissingButton).ToList();

            Assert.Equal(new[] { 229, 230 }, issues.Select(i => i.ButtonId!.Value).Order());
        }

        [Fact]
        public void MissingFieldsUnknownActionsAndBadRegistersAreErrors()
        {
            AuthoringPlan plan = WithFilmPage(0, bs => Replace(Replace(bs, 201, b => b with { Action = new PlanAction("playTitle") }),
                206, b => b with { Action = new PlanAction("dance") }));
            plan = WithPage(plan, 2, bs => Replace(bs, 230, b => b with { Action = b.Action with { Register = 2 } }));

            IReadOnlyList<PlanIssue> issues = PlanValidator.Validate(plan);

            Assert.Contains(issues, i => i.Code == PlanIssueCode.MissingActionField && i.ButtonId == 201);
            Assert.Contains(issues, i => i.Code == PlanIssueCode.UnknownAction && i.ButtonId == 206);
            Assert.Contains(issues, i => i.Code == PlanIssueCode.InvalidRegister && i.ButtonId == 230);
        }

        [Fact]
        public void ButtonsOutsideThePlaneAreErrors()
        {
            AuthoringPlan plan = WithFilmPage(0, bs => Replace(bs, 201, b => b with { X = 1850 }));

            PlanIssue issue = Assert.Single(PlanValidator.Validate(plan), i => i.Code == PlanIssueCode.OutOfFrame);

            Assert.Equal(201, issue.ButtonId);
        }

        [Fact]
        public void OverlappingButtonsAreWarnedUnlessTheyShareAnOverlapGroup()
        {
            AuthoringPlan plan = WithFilmPage(0, bs => Replace(bs, 202, b => b with { X = 200, Y = 30 }));

            PlanIssue issue = Assert.Single(PlanValidator.Validate(plan), i => i.Code == PlanIssueCode.Overlap);

            Assert.Equal(PlanIssueSeverity.Warning, issue.Severity);
            Assert.Contains("202", issue.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(PlanValidator.Validate(SamplePlans.Film()), i => i.Code == PlanIssueCode.Overlap);
        }

        [Fact]
        public void DuplicateIdsAndBadDefaultsAreErrors()
        {
            AuthoringPlan plan = WithFilmPage(1, bs => Replace(bs, 213, b => b with { Id = 201, Up = 201, Down = 201 }));
            plan = plan with { Menus = [plan.Menus[0], plan.Menus[1] with { Pages = [.. plan.Menus[1].Pages.Select(p => p.Id == 3 ? p with { DefaultButton = 5 } : p)] }] };

            IReadOnlyList<PlanIssue> issues = PlanValidator.Validate(plan);

            Assert.Contains(issues, i => i.Code == PlanIssueCode.DuplicateButtonId && i.ButtonId == 201);
            Assert.Contains(issues, i => i.Code == PlanIssueCode.InvalidDefaultButton && i.PageId == 3);
        }

        [Fact]
        public void InFilmIdsThatClashWithAMenuButtonAreErrors()
        {
            AuthoringPlan plan = SamplePlans.Film();
            plan = plan with { InFilmMenu = plan.InFilmMenu! with { MenuButton = 201 } };

            Assert.Contains(PlanValidator.Validate(plan), i => i.Code == PlanIssueCode.InvalidInFilmMenu);
        }

        [Fact]
        public void MissingAndMisSizedImagesAreReported()
        {
            AuthoringPlan plan = SamplePlans.Film();
            string root = Path.Combine("C:", "plan");
            string wrong = Path.Combine(root, "img/201s.rgba");
            string missing = Path.Combine(root, "img/202n.rgba");

            long? Length(string path) => path switch
            {
                _ when path == missing => null,
                _ when path == wrong => 12,
                _ when path.EndsWith("hint.rgba", StringComparison.Ordinal) => 200 * 60 * 4,
                _ when path.EndsWith(".rgba", StringComparison.Ordinal) => 100 * 60 * 4,
                _ => 1000,
            };

            IReadOnlyList<PlanIssue> issues = PlanValidator.Validate(plan, root, Length);

            Assert.Equal(2, issues.Count);
            Assert.Contains(issues, i => i.Code == PlanIssueCode.MissingImage && i.ButtonId == 202);
            Assert.Contains(issues, i => i.Code == PlanIssueCode.ImageSizeMismatch && i.ButtonId == 201 && i.Message.Contains("24000", StringComparison.Ordinal));
        }

        [Fact]
        public void MissingMenuMediaIsReported()
        {
            IReadOnlyList<PlanIssue> issues = PlanValidator.Validate(SamplePlans.Film(), "plan", path => path.EndsWith(".rgba", StringComparison.Ordinal) ? (path.EndsWith("hint.rgba", StringComparison.Ordinal) ? 48000 : 24000) : null);

            Assert.Equal(4, issues.Count(i => i.Code == PlanIssueCode.MissingMedia));
        }

        private static AuthoringPlan WithPage(AuthoringPlan plan, int pageIndex, Func<IReadOnlyList<PlanButton>, IReadOnlyList<PlanButton>> change)
        {
            PlanMenu film = plan.Menus[1];
            List<PlanPage> pages = film.Pages.ToList();
            pages[pageIndex] = pages[pageIndex] with { Buttons = change(pages[pageIndex].Buttons) };
            return plan with { Menus = [plan.Menus[0], film with { Pages = pages }] };
        }
    }
}
