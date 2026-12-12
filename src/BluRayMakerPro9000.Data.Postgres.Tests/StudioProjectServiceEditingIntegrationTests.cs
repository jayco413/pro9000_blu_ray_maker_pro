using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.AppSupport.Safety;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Data.Postgres.Connection;
using BluRayMakerPro9000.Data.Postgres.Export;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Data.Postgres.Tests
{
    [Collection(LocalPostgresCollection.Name)]
    public class StudioProjectServiceEditingIntegrationTests
    {
        private readonly LocalPostgresDatabase _database;

        public StudioProjectServiceEditingIntegrationTests(LocalPostgresDatabase database)
        {
            _database = database;
        }

        private StudioDatabaseConnectionFactory Factory => new(_database.ConnectionString);

        private StudioProjectService CreateService()
        {
            StudioDatabaseConnectionFactory factory = Factory;
            return new StudioProjectService(
                new ProjectRepository(factory),
                new AssetRepository(factory),
                new TitleRepository(factory),
                new ChapterRepository(factory),
                new ProjectSnapshotReader(factory),
                new ProjectImporter(factory),
                factory,
                new SystemStudioFileSystem(),
                new ReadOnlyRootGuard([]),
                TimeProvider.System);
        }

        private async Task<(string Slug, Project Project, Asset Video, Title Title)> SeedAsync(string slug)
        {
            Project project = await new ProjectRepository(Factory).AddAsync(
                new Project { ProjectId = Guid.Empty, Slug = slug, DisplayName = slug, DiscTitle = slug }, CancellationToken.None);
            Asset video = await new AssetRepository(Factory).AddAsync(
                new Asset { AssetId = Guid.Empty, ProjectId = project.ProjectId, AssetKind = AssetKind.Video, DisplayName = "v.dv", SourcePath = "S:/v.dv", RightsStatus = RightsStatus.Owned },
                CancellationToken.None);
            TitleRepository titles = new(Factory);
            Title title = await titles.AddAsync(
                new Title { TitleId = Guid.Empty, ProjectId = project.ProjectId, TitleKind = TitleKind.Feature, DisplayName = "Feature", SortOrder = 1 }, CancellationToken.None);
            await titles.AddSegmentAsync(
                new TitleSegment
                {
                    TitleSegmentId = Guid.Empty, TitleId = title.TitleId, SortOrder = 1, AssetId = video.AssetId,
                    SourceStart = Timecode.Zero, SourceEnd = Timecode.FromMilliseconds(600_000),
                },
                CancellationToken.None);
            return (slug, project, video, title);
        }

        [LocalPostgresFact]
        public async Task ProjectSettingsAreUpdatedAndValidated()
        {
            StudioProjectService service = CreateService();
            (string slug, Project project, _, _) = await SeedAsync("edit-project");
            Menu menu = await new MenuRepository(Factory).AddMenuAsync(new Menu { MenuId = Guid.Empty, ProjectId = project.ProjectId, MenuName = "Main" }, CancellationToken.None);

            Project updated = await service.UpdateProjectAsync(
                slug,
                project with
                {
                    DisplayName = "New name", DiscTitle = "NEW", DiscCapacityBytes = 50_000_000_000, SafetyMarginBytes = 1_000_000, VideoSystem = VideoSystem.Pal,
                    IsRegionFree = false, FirstPlayMenuId = menu.MenuId, TopMenuId = menu.MenuId, Slug = "ignored-slug", IsArchived = true,
                },
                CancellationToken.None);

            Assert.Equal("edit-project", updated.Slug);
            Assert.False(updated.IsArchived);
            Assert.Equal(("New name", "NEW", 50_000_000_000, VideoSystem.Pal, false), (updated.DisplayName, updated.DiscTitle, updated.DiscCapacityBytes, updated.VideoSystem, updated.IsRegionFree));
            Assert.Equal(menu.MenuId, updated.FirstPlayMenuId);
            Assert.Equal(project.RowVersion + 1, updated.RowVersion);
            await Assert.ThrowsAsync<ConcurrencyConflictException>(() => service.UpdateProjectAsync(slug, project with { DisplayName = "Stale" }, CancellationToken.None));
            StudioValidationException invalid = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.UpdateProjectAsync(slug, updated with { DiscTitle = " ", SafetyMarginBytes = updated.DiscCapacityBytes, TopMenuId = Guid.NewGuid() }, CancellationToken.None));
            Assert.Equal(["project.capacity", "project.disc-title", "project.unknown-menu"], invalid.Issues.Select(i => i.Code).Order(StringComparer.Ordinal).ToArray());
        }

        [LocalPostgresFact]
        public async Task TitlesAreUpdatedAndDeletedUnlessAMenuStillPlaysThem()
        {
            StudioProjectService service = CreateService();
            (string slug, Project project, _, Title title) = await SeedAsync("edit-title");

            Title updated = await service.UpdateTitleAsync(slug, title with { DisplayName = "Renamed", ReleaseYear = 2009, PriorityWeight = 2.5m, IsInPlayAll = true, Notes = "n" }, CancellationToken.None);

            Assert.Equal(("Renamed", 2009, 2.5m, true), (updated.DisplayName, updated.ReleaseYear, updated.PriorityWeight, updated.IsInPlayAll));
            await Assert.ThrowsAsync<ConcurrencyConflictException>(() => service.UpdateTitleAsync(slug, title with { DisplayName = "Stale" }, CancellationToken.None));
            StudioValidationException invalid = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.UpdateTitleAsync(slug, updated with { DisplayName = "", PriorityWeight = 0 }, CancellationToken.None));
            Assert.Equal(["title.display-name", "title.priority-weight"], invalid.Issues.Select(i => i.Code).Order(StringComparer.Ordinal).ToArray());

            MenuRepository menus = new(Factory);
            Menu menu = await menus.AddMenuAsync(new Menu { MenuId = Guid.Empty, ProjectId = project.ProjectId, MenuName = "Main" }, CancellationToken.None);
            MenuPage page = await menus.AddPageAsync(new MenuPage { MenuPageId = Guid.Empty, MenuId = menu.MenuId, PageNumber = 0, PageName = "Home" }, CancellationToken.None);
            MenuElement play = await menus.AddElementAsync(
                new MenuElement
                {
                    MenuElementId = Guid.Empty, MenuPageId = page.MenuPageId, ElementKind = MenuElementKind.Button, ElementName = "Play", X = 1, Y = 1, Width = 100, Height = 50,
                    ActionJson = $"{{\"kind\":\"play_title\",\"title\":\"{title.TitleId}\"}}",
                },
                CancellationToken.None);

            StudioValidationException refused = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.DeleteTitleAsync(slug, title.TitleId, updated.RowVersion, CancellationToken.None));
            await menus.DeleteElementAsync(play.MenuElementId, CancellationToken.None);
            await Assert.ThrowsAsync<ConcurrencyConflictException>(() => service.DeleteTitleAsync(slug, title.TitleId, 99, CancellationToken.None));
            await service.DeleteTitleAsync(slug, title.TitleId, updated.RowVersion, CancellationToken.None);

            Assert.Contains(refused.Issues, i => i.Code == "action.unknown-title");
            Assert.Empty((await service.GetSnapshotAsync(slug, CancellationToken.None)).Titles);
            await Assert.ThrowsAsync<StudioCommandException>(() => service.DeleteTitleAsync(slug, title.TitleId, 1, CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task ChaptersAreUpdatedWithTheRulesAndDeletingOneClosesTheNumberingGap()
        {
            StudioProjectService service = CreateService();
            (string slug, _, _, Title title) = await SeedAsync("edit-chapter");
            Chapter one = (await service.AddChapterAsync(slug, "Feature", "One", Timecode.Zero, null, null, CancellationToken.None)).Chapter;
            Chapter two = (await service.AddChapterAsync(slug, "Feature", "Two", Timecode.FromMilliseconds(60_000), null, null, CancellationToken.None)).Chapter;
            Chapter three = (await service.AddChapterAsync(slug, "Feature", "Three", Timecode.FromMilliseconds(120_000), null, null, CancellationToken.None)).Chapter;

            (Chapter renamed, _) = await service.UpdateChapterAsync(slug, two with { ChapterName = "Second", Start = Timecode.FromMilliseconds(70_000) }, CancellationToken.None);
            StudioValidationException beyondEnd = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.UpdateChapterAsync(slug, three with { Start = Timecode.FromMilliseconds(700_000) }, CancellationToken.None));
            StudioValidationException outOfOrder = await Assert.ThrowsAsync<StudioValidationException>(
                () => service.UpdateChapterAsync(slug, three with { Start = Timecode.FromMilliseconds(10_000) }, CancellationToken.None));
            await service.DeleteChapterAsync(slug, two.ChapterId, CancellationToken.None);

            Assert.Equal(("Second", 70_000), (renamed.ChapterName, (int)renamed.Start.TotalMilliseconds));
            Assert.Contains(beyondEnd.Issues, i => i.Code == "chapter.outside-duration");
            Assert.NotEmpty(outOfOrder.Issues);
            (_, IReadOnlyList<Chapter> chapters) = await service.ListChaptersAsync(slug, title.TitleId.ToString(), CancellationToken.None);
            Assert.Equal([(1, "One"), (2, "Three")], chapters.Select(c => (c.ChapterNumber, c.ChapterName)).ToArray());
            Assert.Equal(one.ChapterId, chapters[0].ChapterId);
            await Assert.ThrowsAsync<StudioCommandException>(() => service.DeleteChapterAsync(slug, two.ChapterId, CancellationToken.None));
            await Assert.ThrowsAsync<StudioCommandException>(() => service.UpdateChapterAsync(slug, two, CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task AssetsAreUpdatedAndDeletedOnlyWhenNothingUsesThem()
        {
            StudioProjectService service = CreateService();
            (string slug, Project project, Asset video, _) = await SeedAsync("edit-asset");
            Asset spare = await new AssetRepository(Factory).AddAsync(
                new Asset { AssetId = Guid.Empty, ProjectId = project.ProjectId, AssetKind = AssetKind.Image, DisplayName = "spare.png", SourcePath = "S:/spare.png" }, CancellationToken.None);

            Asset updated = await service.UpdateAssetAsync(
                slug, video with { DisplayName = "Feature video", RightsStatus = RightsStatus.Licensed, RightsNote = "licence 42", Notes = "n", SourcePath = "ignored" }, CancellationToken.None);

            Assert.Equal(("Feature video", RightsStatus.Licensed, "licence 42", "n", "S:/v.dv"), (updated.DisplayName, updated.RightsStatus, updated.RightsNote, updated.Notes, updated.SourcePath));
            await Assert.ThrowsAsync<ConcurrencyConflictException>(() => service.UpdateAssetAsync(slug, video with { Notes = "stale" }, CancellationToken.None));
            await Assert.ThrowsAsync<StudioValidationException>(() => service.UpdateAssetAsync(slug, updated with { DisplayName = " " }, CancellationToken.None));
            StudioCommandException inUse = await Assert.ThrowsAsync<StudioCommandException>(
                () => service.DeleteAssetAsync(slug, video.AssetId, updated.RowVersion, CancellationToken.None));
            await service.DeleteAssetAsync(slug, spare.AssetId, spare.RowVersion, CancellationToken.None);

            Assert.Contains("title segment of 'Feature'", inUse.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(await service.ListAssetsAsync(slug, CancellationToken.None), a => a.AssetId == spare.AssetId);
            await Assert.ThrowsAsync<StudioCommandException>(() => service.DeleteAssetAsync(slug, spare.AssetId, spare.RowVersion, CancellationToken.None));
        }
    }
}
