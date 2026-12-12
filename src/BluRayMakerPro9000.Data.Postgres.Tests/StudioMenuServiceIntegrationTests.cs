using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Data.Postgres.Connection;
using BluRayMakerPro9000.Data.Postgres.Export;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Data.Postgres.Tests
{
    [Collection(LocalPostgresCollection.Name)]
    public class StudioMenuServiceIntegrationTests
    {
        private const string Action = "{\"kind\":\"return_to_menu\"}";

        private readonly LocalPostgresDatabase _database;

        public StudioMenuServiceIntegrationTests(LocalPostgresDatabase database)
        {
            _database = database;
        }

        private StudioMenuService CreateService()
        {
            StudioDatabaseConnectionFactory factory = new(_database.ConnectionString);
            return new StudioMenuService(new ProjectSnapshotReader(factory), new MenuRepository(factory));
        }

        private async Task<string> NewProjectAsync(string slug)
        {
            await new ProjectRepository(new StudioDatabaseConnectionFactory(_database.ConnectionString)).AddAsync(
                new Project { ProjectId = Guid.Empty, Slug = slug, DisplayName = slug, DiscTitle = slug }, CancellationToken.None);
            return slug;
        }

        private static MenuElement Button(Guid pageId, string name, int x = 100) => new()
        {
            MenuElementId = Guid.Empty, MenuPageId = pageId, ElementKind = MenuElementKind.Button, ElementName = name, X = x, Y = 100, Width = 200, Height = 80, ActionJson = Action,
        };

        [LocalPostgresFact]
        public async Task ADesignerSessionBuildsLoadsAndTearsDownAMenu()
        {
            StudioMenuService service = CreateService();
            string slug = await NewProjectAsync("menu-design");

            Menu menu = await service.AddMenuAsync(slug, new Menu { MenuId = Guid.NewGuid(), ProjectId = Guid.Empty, MenuName = "Main" }, CancellationToken.None);
            MenuPage page = await service.AddPageAsync(slug, new MenuPage { MenuPageId = Guid.Empty, MenuId = menu.MenuId, PageNumber = 0, PageName = "Home" }, CancellationToken.None);
            MenuElement play = await service.AddElementAsync(slug, Button(page.MenuPageId, "Play"), CancellationToken.None);
            MenuElement extras = await service.AddElementAsync(slug, Button(page.MenuPageId, "Extras", 400) with { LeftElementId = play.MenuElementId }, CancellationToken.None);
            play = await service.UpdateElementAsync(slug, play with { RightElementId = extras.MenuElementId, LabelText = "Play" }, CancellationToken.None);
            await service.SetDefaultElementAsync(slug, page.MenuPageId, play.MenuElementId, CancellationToken.None);
            menu = await service.UpdateMenuAsync(slug, menu with { MenuName = "Main menu" }, CancellationToken.None);
            page = await service.UpdatePageAsync(slug, page with { PageName = "Start", PageNumber = 1, DefaultElementId = play.MenuElementId }, CancellationToken.None);

            MenuDesign design = await service.GetMenuAsync(slug, "main MENU", CancellationToken.None);

            Assert.Equal(menu.MenuId, design.Menu.MenuId);
            MenuPageDesign loaded = Assert.Single(design.Pages);
            Assert.Equal("Start", loaded.Page.PageName);
            Assert.Equal(play.MenuElementId, loaded.Page.DefaultElementId);
            Assert.Equal(["Extras", "Play"], loaded.Elements.Select(e => e.ElementName).Order(StringComparer.Ordinal).ToArray());
            Assert.Equal("Main menu", Assert.Single(await service.ListMenusAsync(slug, CancellationToken.None)).MenuName);

            await service.DeleteElementAsync(slug, extras.MenuElementId, CancellationToken.None);
            MenuElement reloaded = Assert.Single((await service.GetMenuAsync(slug, menu.MenuId.ToString(), CancellationToken.None)).Pages[0].Elements);
            Assert.Null(reloaded.RightElementId);
            await service.DeletePageAsync(slug, page.MenuPageId, CancellationToken.None);
            await service.DeleteMenuAsync(slug, menu.MenuId, menu.RowVersion, CancellationToken.None);
            Assert.Empty(await service.ListMenusAsync(slug, CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task EditsThatBreakTheMenuRulesAreRefusedWithIssuesAndStoreNothing()
        {
            StudioMenuService service = CreateService();
            string slug = await NewProjectAsync("menu-refusals");
            Menu menu = await service.AddMenuAsync(slug, new Menu { MenuId = Guid.Empty, ProjectId = Guid.Empty, MenuName = "Main" }, CancellationToken.None);
            MenuPage page = await service.AddPageAsync(slug, new MenuPage { MenuPageId = Guid.Empty, MenuId = menu.MenuId, PageNumber = 0, PageName = "Home" }, CancellationToken.None);
            MenuPage other = await service.AddPageAsync(slug, new MenuPage { MenuPageId = Guid.Empty, MenuId = menu.MenuId, PageNumber = 1, PageName = "Other" }, CancellationToken.None);
            MenuElement play = await service.AddElementAsync(slug, Button(page.MenuPageId, "Play"), CancellationToken.None);
            MenuElement elsewhere = await service.AddElementAsync(slug, Button(other.MenuPageId, "Elsewhere"), CancellationToken.None);

            StudioValidationException outside = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.AddElementAsync(slug, Button(page.MenuPageId, "Wide") with { Width = 2000 }, CancellationToken.None));
            StudioValidationException neighbor = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.UpdateElementAsync(slug, play with { UpElementId = elsewhere.MenuElementId }, CancellationToken.None));
            StudioValidationException defaultOnOtherPage = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.SetDefaultElementAsync(slug, page.MenuPageId, elsewhere.MenuElementId, CancellationToken.None));
            StudioValidationException duplicatePage = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.AddPageAsync(slug, new MenuPage { MenuPageId = Guid.Empty, MenuId = menu.MenuId, PageNumber = 1, PageName = "Dup" }, CancellationToken.None));
            StudioValidationException duplicateMenu = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.AddMenuAsync(slug, new Menu { MenuId = Guid.Empty, ProjectId = Guid.Empty, MenuName = "Main" }, CancellationToken.None));
            StudioValidationException badAction = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.AddElementAsync(slug, Button(page.MenuPageId, "Bad") with { ActionJson = "{\"kind\":\"nonsense\"}" }, CancellationToken.None));

            Assert.Contains(outside.Issues, i => i.Code == "menu.element-outside-plane");
            Assert.Contains(neighbor.Issues, i => i.Code == "menu.neighbor-not-button");
            Assert.Contains(defaultOnOtherPage.Issues, i => i.Code == "menu.default-not-button");
            Assert.Contains(duplicatePage.Issues, i => i.Code == "menu.duplicate-page-number");
            Assert.Contains(duplicateMenu.Issues, i => i.Code == "menu.duplicate-name");
            Assert.Contains(badAction.Issues, i => i.Code == "action.invalid");
            MenuDesign stored = await service.GetMenuAsync(slug, "Main", CancellationToken.None);
            Assert.Equal(2, stored.Pages.Count);
            Assert.All(stored.Pages, p => Assert.Single(p.Elements));
            await Assert.ThrowsAsync<StudioCommandException>(() => service.GetMenuAsync(slug, "Nope", CancellationToken.None));
            await Assert.ThrowsAsync<StudioCommandException>(() => service.DeleteElementAsync(slug, Guid.NewGuid(), CancellationToken.None));
            await Assert.ThrowsAsync<StudioCommandException>(() => service.ListMenusAsync("no-such-project", CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task DeletingAMenuOrPageThatAButtonStillTargetsIsRefusedAndAStaleMenuConflicts()
        {
            StudioMenuService service = CreateService();
            string slug = await NewProjectAsync("menu-targets");
            Menu menu = await service.AddMenuAsync(slug, new Menu { MenuId = Guid.Empty, ProjectId = Guid.Empty, MenuName = "Main" }, CancellationToken.None);
            Menu sub = await service.AddMenuAsync(slug, new Menu { MenuId = Guid.Empty, ProjectId = Guid.Empty, MenuName = "Sub" }, CancellationToken.None);
            MenuPage page = await service.AddPageAsync(slug, new MenuPage { MenuPageId = Guid.Empty, MenuId = menu.MenuId, PageNumber = 0, PageName = "Home" }, CancellationToken.None);
            MenuPage subPage = await service.AddPageAsync(slug, new MenuPage { MenuPageId = Guid.Empty, MenuId = sub.MenuId, PageNumber = 0, PageName = "Sub home" }, CancellationToken.None);
            await service.AddElementAsync(
                slug,
                Button(page.MenuPageId, "Go") with { ActionJson = $"{{\"kind\":\"go_page\",\"menu\":\"{sub.MenuId}\",\"page\":0}}" },
                CancellationToken.None);

            StudioValidationException menuRefused = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.DeleteMenuAsync(slug, sub.MenuId, sub.RowVersion, CancellationToken.None));
            StudioValidationException pageRefused = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.DeletePageAsync(slug, subPage.MenuPageId, CancellationToken.None));
            await service.UpdateMenuAsync(slug, menu with { MenuName = "Renamed" }, CancellationToken.None);
            await Assert.ThrowsAsync<ConcurrencyConflictException>(() => service.UpdateMenuAsync(slug, menu with { MenuName = "Stale" }, CancellationToken.None));

            Assert.Contains(menuRefused.Issues, i => i.Code == "action.unknown-menu");
            Assert.Contains(pageRefused.Issues, i => i.Code == "action.unknown-page");
        }
    }
}
