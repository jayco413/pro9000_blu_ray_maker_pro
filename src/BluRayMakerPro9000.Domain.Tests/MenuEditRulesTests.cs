using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;

namespace BluRayMakerPro9000.Domain.Tests
{
    public class MenuEditRulesTests
    {
        private const string Action = "{\"kind\":\"return_to_menu\"}";

        private static readonly Guid MenuId = Guid.NewGuid();
        private static readonly Guid PageId = Guid.NewGuid();
        private static readonly Guid ButtonA = Guid.NewGuid();
        private static readonly Guid ButtonB = Guid.NewGuid();

        private static ProjectSnapshot Snapshot(params MenuElement[] elements) => new()
        {
            Project = new Project { ProjectId = SampleProject.ProjectId, Slug = "p", DisplayName = "p", DiscTitle = "p" },
            Assets = [new Asset { AssetId = SampleProject.AssetId, ProjectId = SampleProject.ProjectId, AssetKind = AssetKind.Image, DisplayName = "bg", SourcePath = "x" }],
            Menus = [new Menu { MenuId = MenuId, ProjectId = SampleProject.ProjectId, MenuName = "Main" }],
            MenuPages = [new MenuPage { MenuPageId = PageId, MenuId = MenuId, PageNumber = 0, PageName = "Home", DefaultElementId = elements.Length > 0 ? elements[0].MenuElementId : null }],
            MenuElements = elements,
        };

        private static MenuElement Button(Guid id, string name, int x = 100) => new()
        {
            MenuElementId = id, MenuPageId = PageId, ElementKind = MenuElementKind.Button, ElementName = name, X = x, Y = 100, Width = 200, Height = 80, ActionJson = Action,
        };

        [Fact]
        public void AValidMenuHasNoErrors()
        {
            Assert.Empty(MenuEditRules.Errors(Snapshot(Button(ButtonA, "A"), Button(ButtonB, "B", 400))));
        }

        [Fact]
        public void AMenuWithNoPagesIsNotAnErrorWhileItIsBeingBuilt()
        {
            ProjectSnapshot snapshot = Snapshot() with { MenuPages = [] };

            Assert.Empty(MenuEditRules.Errors(snapshot));
        }

        [Fact]
        public void AnElementOutsideThePlaneIsANewError()
        {
            ProjectSnapshot before = Snapshot(Button(ButtonA, "A"));
            ProjectSnapshot after = before with { MenuElements = [Button(ButtonA, "A") with { X = 1800 }] };

            ValidationIssue issue = Assert.Single(MenuEditRules.NewErrors(before, after));

            Assert.Equal("menu.element-outside-plane", issue.Code);
        }

        [Fact]
        public void ErrorsThatWereAlreadyThereDoNotBlockAnUnrelatedEdit()
        {
            ProjectSnapshot before = Snapshot(Button(ButtonA, "A") with { X = 1800 }, Button(ButtonB, "B", 400));
            ProjectSnapshot after = before with { MenuElements = [before.MenuElements[0], Button(ButtonB, "B", 500)] };

            Assert.Single(MenuEditRules.Errors(before));
            Assert.Empty(MenuEditRules.NewErrors(before, after));
        }

        [Fact]
        public void ANeighborOnAnotherPageOrThatIsNotAButtonIsRefused()
        {
            ProjectSnapshot before = Snapshot(Button(ButtonA, "A"));
            ProjectSnapshot after = before with { MenuElements = [Button(ButtonA, "A") with { RightElementId = Guid.NewGuid() }] };

            Assert.Contains(MenuEditRules.NewErrors(before, after), issue => issue.Code == "menu.neighbor-not-button");
        }

        [Fact]
        public void ADefaultSelectionThatIsNotAButtonIsRefused()
        {
            ProjectSnapshot before = Snapshot(Button(ButtonA, "A"));
            ProjectSnapshot after = before with { MenuPages = [before.MenuPages[0] with { DefaultElementId = Guid.NewGuid() }] };

            Assert.Contains(MenuEditRules.NewErrors(before, after), issue => issue.Code == "menu.default-not-button");
        }

        [Fact]
        public void DuplicateNamesAndNumbersAreRefused()
        {
            ProjectSnapshot before = Snapshot(Button(ButtonA, "A"));
            ProjectSnapshot after = before with
            {
                Menus = [.. before.Menus, before.Menus[0] with { MenuId = Guid.NewGuid() }],
                MenuPages = [.. before.MenuPages, before.MenuPages[0] with { MenuPageId = Guid.NewGuid(), DefaultElementId = null }],
                MenuElements = [.. before.MenuElements, Button(Guid.NewGuid(), "A", 500)],
            };

            string[] codes = [.. MenuEditRules.NewErrors(before, after).Select(issue => issue.Code).Order(StringComparer.Ordinal)];

            Assert.Equal(["menu.duplicate-element-name", "menu.duplicate-name", "menu.duplicate-page-number"], codes);
        }

        [Fact]
        public void AssetsOfOtherProjectsAndButtonsWithoutActionsAreRefused()
        {
            ProjectSnapshot before = Snapshot(Button(ButtonA, "A"));
            ProjectSnapshot after = before with
            {
                Menus = [before.Menus[0] with { BackgroundAssetId = Guid.NewGuid() }],
                MenuElements = [Button(ButtonA, "A") with { ActionJson = null, NormalAssetId = Guid.NewGuid() }],
            };

            string[] codes = [.. MenuEditRules.NewErrors(before, after).Select(issue => issue.Code).Distinct().Order(StringComparer.Ordinal)];

            Assert.Contains("menu.unknown-asset", codes);
            Assert.Contains("menu.button-no-action", codes);
        }

        [Fact]
        public void ABlankNameIsRefused()
        {
            ProjectSnapshot before = Snapshot(Button(ButtonA, "A"));
            ProjectSnapshot after = before with { Menus = [before.Menus[0] with { MenuName = " " }] };

            Assert.Contains(MenuEditRules.NewErrors(before, after), issue => issue.Code == "menu.name-empty");
        }

        [Fact]
        public void APageNumberAbove254IsRefused()
        {
            ProjectSnapshot before = Snapshot(Button(ButtonA, "A"));
            ProjectSnapshot after = before with { MenuPages = [before.MenuPages[0] with { PageNumber = 300 }] };

            Assert.Contains(MenuEditRules.NewErrors(before, after), issue => issue.Code == "menu.page-number");
        }
    }
}
