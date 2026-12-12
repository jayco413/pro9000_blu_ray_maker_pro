using BluRayMakerPro9000.Data.Postgres.Connection;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Data.Postgres.Tests
{
    [Collection(LocalPostgresCollection.Name)]
    public class RepositoryIntegrationTests
    {
        private readonly LocalPostgresDatabase _database;

        public RepositoryIntegrationTests(LocalPostgresDatabase database)
        {
            _database = database;
        }

        private StudioDatabaseConnectionFactory Factory => new(_database.ConnectionString);

        [LocalPostgresFact]
        public async Task ProjectsAreCreatedWithDefaultsAndAuditedWithTheActor()
        {
            ProjectRepository projects = new(Factory);

            Project created = await projects.AddAsync(NewProject("audit-check"), CancellationToken.None);

            Assert.NotEqual(Guid.Empty, created.ProjectId);
            Assert.Equal(1, created.RowVersion);
            Assert.Equal(DomainLimits.Bd25CapacityBytes, created.DiscCapacityBytes);
            Assert.Equal($"bdstudio_test/{LocalPostgresDatabase.Actor}", created.Audit!.CreatedBy);
            Assert.Equal(created, await projects.GetBySlugAsync("audit-check", CancellationToken.None));
            Assert.Contains(await projects.ListAsync(false, CancellationToken.None), p => p.Slug == "audit-check");
        }

        [LocalPostgresFact]
        public async Task UpdatesIncrementTheRowVersionAndStaleUpdatesConflict()
        {
            ProjectRepository projects = new(Factory);
            Project created = await projects.AddAsync(NewProject("concurrency-check"), CancellationToken.None);

            Project renamed = await projects.UpdateAsync(created with { DisplayName = "Renamed" }, CancellationToken.None);
            ConcurrencyConflictException conflict = await Assert.ThrowsAsync<ConcurrencyConflictException>(
                () => projects.UpdateAsync(created with { DisplayName = "Stale" }, CancellationToken.None));

            Assert.Equal(2, renamed.RowVersion);
            Assert.Equal("Renamed", (await projects.GetByIdAsync(created.ProjectId, CancellationToken.None))!.DisplayName);
            Assert.Contains("changed by someone else", conflict.Message, StringComparison.Ordinal);
            await Assert.ThrowsAsync<ConcurrencyConflictException>(() => projects.DeleteAsync(created.ProjectId, 1, CancellationToken.None));
            await projects.DeleteAsync(created.ProjectId, renamed.RowVersion, CancellationToken.None);
            await Assert.ThrowsAsync<StudioRecordNotFoundException>(() => projects.UpdateAsync(renamed, CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task TheDatabaseRejectsInvalidRows()
        {
            ProjectRepository projects = new(Factory);
            await projects.AddAsync(NewProject("unique-check"), CancellationToken.None);

            await Assert.ThrowsAsync<Npgsql.PostgresException>(() => projects.AddAsync(NewProject("unique-check"), CancellationToken.None));
            await Assert.ThrowsAsync<FormatException>(() => projects.AddAsync(NewProject("Bad Slug"), CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task TitlesChaptersTracksAndAssetsRoundTrip()
        {
            StudioDatabaseConnectionFactory factory = Factory;
            Project project = await new ProjectRepository(factory).AddAsync(NewProject("children-check"), CancellationToken.None);
            AssetRepository assets = new(factory);
            Asset video = await assets.AddAsync(
                new Asset
                {
                    AssetId = Guid.Empty, ProjectId = project.ProjectId, AssetKind = AssetKind.Video, DisplayName = "feature.dv", SourcePath = "S:/x/feature.dv",
                    SizeBytes = 123, LastWriteDateTime = new DateTimeOffset(2008, 1, 2, 3, 4, 5, TimeSpan.FromHours(-5)), RightsStatus = RightsStatus.Owned,
                },
                CancellationToken.None);
            TitleRepository titles = new(factory);
            Title title = await titles.AddAsync(
                new Title { TitleId = Guid.Empty, ProjectId = project.ProjectId, TitleKind = TitleKind.Feature, DisplayName = "Feature", SortOrder = 1, ProductionNumber = "01" },
                CancellationToken.None);
            TitleSegment segment = await titles.AddSegmentAsync(
                new TitleSegment { TitleSegmentId = Guid.Empty, TitleId = title.TitleId, SortOrder = 1, AssetId = video.AssetId, SourceStart = Timecode.Zero, SourceEnd = Timecode.FromMilliseconds(60_000) },
                CancellationToken.None);
            ChapterRepository chapters = new(factory);
            Chapter chapter = await chapters.AddAsync(
                new Chapter { ChapterId = Guid.Empty, TitleId = title.TitleId, ChapterNumber = 1, ChapterName = "Start", Start = Timecode.FromMilliseconds(1234) },
                CancellationToken.None);
            AudioTrack audio = await new AudioTrackRepository(factory).AddAsync(
                new AudioTrack { AudioTrackId = Guid.Empty, TitleId = title.TitleId, SortOrder = 1, Language = LanguageCode.Parse("eng"), TrackLabel = "Stereo", OffsetMilliseconds = -20 },
                CancellationToken.None);

            Assert.Equal(new DateTimeOffset(2008, 1, 2, 8, 4, 5, TimeSpan.Zero), video.LastWriteDateTime);
            Assert.Equal(Timecode.FromMilliseconds(60_000), Assert.Single(await titles.ListSegmentsAsync(title.TitleId, CancellationToken.None)).EffectiveDuration);
            Assert.Equal(segment.TitleSegmentId, Assert.Single(await titles.ListSegmentsForProjectAsync(project.ProjectId, CancellationToken.None)).TitleSegmentId);
            Assert.Equal(Timecode.FromMilliseconds(1234), Assert.Single(await chapters.ListAsync(title.TitleId, CancellationToken.None)).Start);
            Assert.Equal(-20, Assert.Single(await new AudioTrackRepository(factory).ListAsync(title.TitleId, CancellationToken.None)).OffsetMilliseconds);
            Assert.Equal("{\"kind\": \"return_to_menu\"}", title.EndActionJson);
            Chapter moved = await chapters.UpdateAsync(chapter with { Start = Timecode.FromMilliseconds(5000) }, CancellationToken.None);
            Assert.Equal(5000, moved.Start.TotalMilliseconds);
            await new AudioTrackRepository(factory).DeleteAsync(audio.AudioTrackId, CancellationToken.None);
            Assert.Empty(await new AudioTrackRepository(factory).ListForProjectAsync(project.ProjectId, CancellationToken.None));
            Assert.False(await new ProjectRepository(factory).IsEmptyAsync(project.ProjectId, CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task BuildsRecordResultsAndCacheEntries()
        {
            StudioDatabaseConnectionFactory factory = Factory;
            Project project = await new ProjectRepository(factory).AddAsync(NewProject("build-check"), CancellationToken.None);
            BuildRepository builds = new(factory);

            Build build = await builds.StartAsync(project.ProjectId, "WORKSTATION", "sha256:abc", CancellationToken.None);
            await builds.AddValidationResultAsync(
                new ValidationResult { ValidationResultId = Guid.Empty, BuildId = build.BuildId, CheckName = "libbluray.index", CheckStatus = CheckStatus.Passed },
                CancellationToken.None);
            Build finished = await builds.FinishAsync(build with { BuildStatus = BuildStatus.Succeeded, IsoSizeBytes = 42 }, CancellationToken.None);
            BuildArtifact first = await builds.UpsertArtifactAsync(
                new BuildArtifact { BuildArtifactId = Guid.Empty, ProjectId = project.ProjectId, StageName = "encode", ArtifactKey = "title-01", InputFingerprint = "a", OutputPath = "W:/x.264", OutputSizeBytes = 1 },
                CancellationToken.None);
            BuildArtifact second = await builds.UpsertArtifactAsync(first with { InputFingerprint = "b", OutputSizeBytes = 2 }, CancellationToken.None);

            Assert.Equal(BuildStatus.Succeeded, finished.BuildStatus);
            Assert.NotNull(finished.FinishedDateTime);
            Assert.Equal(CheckStatus.Passed, Assert.Single(await builds.ListValidationResultsAsync(build.BuildId, CancellationToken.None)).CheckStatus);
            Assert.Equal(first.BuildArtifactId, second.BuildArtifactId);
            Assert.Equal("b", (await builds.FindArtifactAsync(project.ProjectId, "encode", "title-01", CancellationToken.None))!.InputFingerprint);
        }

        private static Project NewProject(string slug)
        {
            return new Project { ProjectId = Guid.Empty, Slug = slug, DisplayName = slug, DiscTitle = slug.ToUpperInvariant() };
        }
    }
}
