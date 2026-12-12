using BluRayMakerPro9000.Data.Postgres.Connection;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Data.Postgres.Tests
{
    [Collection(LocalPostgresCollection.Name)]
    public class MenuRepositoryIntegrationTests
    {
        private const string Action = "{\"kind\":\"return_to_menu\"}";

        private readonly LocalPostgresDatabase _database;

        public MenuRepositoryIntegrationTests(LocalPostgresDatabase database)
        {
            _database = database;
        }

        private StudioDatabaseConnectionFactory Factory => new(_database.ConnectionString);

        [LocalPostgresFact]
        public async Task PagesAreReadUpdatedAndDeletedWithTheirElements()
        {
            MenuRepository menus = new(Factory);
            (Project _, Menu menu) = await NewMenuAsync("page-edit");
            MenuPage page = await menus.AddPageAsync(NewPage(menu, 0, "Main"), CancellationToken.None);
            MenuElement button = await menus.AddElementAsync(NewButton(page, "Play"), CancellationToken.None);

            MenuPage renamed = await menus.UpdatePageAsync(
                page with { PageName = "Home", PageNumber = 3, DefaultElementId = button.MenuElementId, SettingsJson = "{\"a\":1}" }, CancellationToken.None);

            Assert.Equal(menu.MenuId, (await menus.GetMenuAsync(menu.MenuId, CancellationToken.None))!.MenuId);
            Assert.Null(await menus.GetMenuAsync(Guid.NewGuid(), CancellationToken.None));
            Assert.Equal("Home", renamed.PageName);
            Assert.Equal(3, renamed.PageNumber);
            Assert.Equal(button.MenuElementId, renamed.DefaultElementId);
            Assert.Equal(renamed, await menus.GetPageAsync(page.MenuPageId, CancellationToken.None));
            Assert.Equal(renamed, Assert.Single(await menus.ListPagesAsync(menu.MenuId, CancellationToken.None)));
            await Assert.ThrowsAsync<StudioRecordNotFoundException>(() => menus.UpdatePageAsync(page with { MenuPageId = Guid.NewGuid() }, CancellationToken.None));

            await menus.DeletePageAsync(page.MenuPageId, CancellationToken.None);

            Assert.Null(await menus.GetPageAsync(page.MenuPageId, CancellationToken.None));
            Assert.Null(await menus.GetElementAsync(button.MenuElementId, CancellationToken.None));
            await Assert.ThrowsAsync<StudioRecordNotFoundException>(() => menus.DeletePageAsync(page.MenuPageId, CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task ElementsAreUpdatedAndTheDatabaseKeepsRejectingBadGeometry()
        {
            MenuRepository menus = new(Factory);
            (Project _, Menu menu) = await NewMenuAsync("element-edit");
            MenuPage page = await menus.AddPageAsync(NewPage(menu, 0, "Main"), CancellationToken.None);
            MenuElement first = await menus.AddElementAsync(NewButton(page, "A"), CancellationToken.None);
            MenuElement second = await menus.AddElementAsync(NewButton(page, "B") with { X = 400 }, CancellationToken.None);

            MenuElement moved = await menus.UpdateElementAsync(
                first with
                {
                    ElementName = "Play", X = 10, Y = 20, Width = 300, Height = 90, ZOrder = 5, LabelText = "Play it", IsAutoAction = true,
                    RightElementId = second.MenuElementId, StyleJson = "{\"font\":\"x\"}",
                },
                CancellationToken.None);

            Assert.Equal("Play", moved.ElementName);
            Assert.Equal((10, 20, 300, 90, 5), (moved.X, moved.Y, moved.Width, moved.Height, moved.ZOrder));
            Assert.True(moved.IsAutoAction);
            Assert.Equal(second.MenuElementId, moved.RightElementId);
            Assert.Equal(moved, await menus.GetElementAsync(first.MenuElementId, CancellationToken.None));
            Assert.Equal(["Play", "B"], (await menus.ListElementsAsync(page.MenuPageId, CancellationToken.None)).Select(e => e.ElementName).Order(StringComparer.Ordinal).Reverse().ToArray());
            await Assert.ThrowsAsync<Npgsql.PostgresException>(() => menus.UpdateElementAsync(moved with { Width = 5000 }, CancellationToken.None));
            await Assert.ThrowsAsync<StudioRecordNotFoundException>(() => menus.UpdateElementAsync(moved with { MenuElementId = Guid.NewGuid() }, CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task DeletingAnElementClearsTheDefaultSelectionAndEveryNeighborLinkToIt()
        {
            MenuRepository menus = new(Factory);
            (Project _, Menu menu) = await NewMenuAsync("element-delete");
            MenuPage page = await menus.AddPageAsync(NewPage(menu, 0, "Main"), CancellationToken.None);
            MenuElement target = await menus.AddElementAsync(NewButton(page, "Target"), CancellationToken.None);
            MenuElement other = await menus.AddElementAsync(NewButton(page, "Other") with { X = 400 }, CancellationToken.None);
            other = await menus.UpdateElementAsync(
                other with { UpElementId = target.MenuElementId, DownElementId = target.MenuElementId, LeftElementId = target.MenuElementId, RightElementId = other.MenuElementId },
                CancellationToken.None);
            await menus.SetDefaultElementAsync(page.MenuPageId, target.MenuElementId, CancellationToken.None);

            await menus.DeleteElementAsync(target.MenuElementId, CancellationToken.None);

            MenuElement reloaded = (await menus.GetElementAsync(other.MenuElementId, CancellationToken.None))!;
            Assert.Null(reloaded.UpElementId);
            Assert.Null(reloaded.DownElementId);
            Assert.Null(reloaded.LeftElementId);
            Assert.Equal(other.MenuElementId, reloaded.RightElementId);
            Assert.Null((await menus.GetPageAsync(page.MenuPageId, CancellationToken.None))!.DefaultElementId);
            Assert.Null(await menus.GetElementAsync(target.MenuElementId, CancellationToken.None));
            await Assert.ThrowsAsync<StudioRecordNotFoundException>(() => menus.DeleteElementAsync(target.MenuElementId, CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task DeletingAMenuClearsTheProjectReferencesAndHonorsTheRowVersion()
        {
            StudioDatabaseConnectionFactory factory = Factory;
            MenuRepository menus = new(factory);
            ProjectRepository projects = new(factory);
            (Project project, Menu menu) = await NewMenuAsync("menu-delete");
            Menu other = await menus.AddMenuAsync(new Menu { MenuId = Guid.Empty, ProjectId = project.ProjectId, MenuName = "Other" }, CancellationToken.None);
            await projects.UpdateAsync(project with { FirstPlayMenuId = menu.MenuId, TopMenuId = other.MenuId }, CancellationToken.None);
            MenuPage page = await menus.AddPageAsync(NewPage(menu, 0, "Main"), CancellationToken.None);
            await menus.AddElementAsync(NewButton(page, "Play"), CancellationToken.None);

            await Assert.ThrowsAsync<ConcurrencyConflictException>(() => menus.DeleteMenuAsync(menu.MenuId, menu.RowVersion + 5, CancellationToken.None));
            await menus.DeleteMenuAsync(menu.MenuId, menu.RowVersion, CancellationToken.None);

            Project reloaded = (await projects.GetByIdAsync(project.ProjectId, CancellationToken.None))!;
            Assert.Null(reloaded.FirstPlayMenuId);
            Assert.Equal(other.MenuId, reloaded.TopMenuId);
            Assert.Null(await menus.GetMenuAsync(menu.MenuId, CancellationToken.None));
            Assert.Null(await menus.GetPageAsync(page.MenuPageId, CancellationToken.None));
            await Assert.ThrowsAsync<StudioRecordNotFoundException>(() => menus.DeleteMenuAsync(menu.MenuId, menu.RowVersion, CancellationToken.None));
        }

        private async Task<(Project Project, Menu Menu)> NewMenuAsync(string slug)
        {
            Project project = await new ProjectRepository(Factory).AddAsync(
                new Project { ProjectId = Guid.Empty, Slug = slug, DisplayName = slug, DiscTitle = slug }, CancellationToken.None);
            Menu menu = await new MenuRepository(Factory).AddMenuAsync(
                new Menu { MenuId = Guid.Empty, ProjectId = project.ProjectId, MenuName = "Main menu" }, CancellationToken.None);
            return (project, menu);
        }

        private static MenuPage NewPage(Menu menu, int number, string name)
        {
            return new MenuPage { MenuPageId = Guid.Empty, MenuId = menu.MenuId, PageNumber = number, PageName = name };
        }

        private static MenuElement NewButton(MenuPage page, string name)
        {
            return new MenuElement
            {
                MenuElementId = Guid.Empty, MenuPageId = page.MenuPageId, ElementKind = MenuElementKind.Button, ElementName = name,
                X = 100, Y = 100, Width = 200, Height = 80, ActionJson = Action,
            };
        }
    }
}
