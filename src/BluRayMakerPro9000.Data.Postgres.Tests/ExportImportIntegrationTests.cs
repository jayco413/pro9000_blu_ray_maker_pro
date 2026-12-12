using BluRayMakerPro9000.Data.Postgres.Connection;
using BluRayMakerPro9000.Data.Postgres.Export;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Data.Postgres.Tests
{
    [Collection(LocalPostgresCollection.Name)]
    public class ExportImportIntegrationTests
    {
        private readonly LocalPostgresDatabase _database;

        public ExportImportIntegrationTests(LocalPostgresDatabase database)
        {
            _database = database;
        }

        private StudioDatabaseConnectionFactory Factory => new(_database.ConnectionString);

        [LocalPostgresFact]
        public async Task ImportThenExportReproducesTheFileByteForByte()
        {
            ProjectSnapshot sample = SampleSnapshots.Complete("roundtrip-check");
            string expected = ProjectJsonWriter.Write(sample);

            ProjectImportResult result = await new ProjectImporter(Factory).ImportAsync(
                ProjectJsonReader.Read(expected), new ProjectImportOptions(), Guid.NewGuid, CancellationToken.None);
            ProjectSnapshot? stored = await new ProjectSnapshotReader(Factory).LoadAsync("roundtrip-check", CancellationToken.None);

            Assert.True(result.CreatedProject);
            Assert.Equal(sample.Project.ProjectId, result.ProjectId);
            Assert.Equal(2, result.RowCounts["menu_element"]);
            Assert.Equal(expected, ProjectJsonWriter.Write(stored!));
            Assert.Equal(sample.Project.TopMenuId, stored!.Project.TopMenuId);
        }

        [LocalPostgresFact]
        public async Task ImportFillsAnEmptyExistingProjectButNeverOneWithContent()
        {
            ProjectRepository projects = new(Factory);
            Project empty = await projects.AddAsync(
                new Project { ProjectId = Guid.Empty, Slug = "empty-target", DisplayName = "x", DiscTitle = "x" }, CancellationToken.None);
            ProjectImporter importer = new(Factory);
            ProjectSnapshot sample = SampleSnapshots.Complete("ignored-slug");

            ProjectImportResult filled = await importer.ImportAsync(
                sample, new ProjectImportOptions { TargetSlug = "empty-target", AssignNewIds = true }, Guid.NewGuid, CancellationToken.None);
            ProjectImportException refused = await Assert.ThrowsAsync<ProjectImportException>(() => importer.ImportAsync(
                sample, new ProjectImportOptions { TargetSlug = "empty-target", AssignNewIds = true }, Guid.NewGuid, CancellationToken.None));

            Assert.False(filled.CreatedProject);
            Assert.Equal(empty.ProjectId, filled.ProjectId);
            Assert.Contains("already has content", refused.Message, StringComparison.Ordinal);
            ProjectSnapshot? stored = await new ProjectSnapshotReader(Factory).LoadAsync("empty-target", CancellationToken.None);
            Assert.Equal(2, stored!.Titles.Count);
            Assert.Equal(sample.Project.DisplayName, stored.Project.DisplayName);
        }

        [LocalPostgresFact]
        public async Task AFailedImportLeavesNothingBehind()
        {
            ProjectSnapshot broken = SampleSnapshots.Complete("broken-import");
            broken = broken with { Chapters = [.. broken.Chapters, broken.Chapters[0] with { ChapterId = Guid.NewGuid() }] };

            await Assert.ThrowsAsync<Npgsql.PostgresException>(() => new ProjectImporter(Factory).ImportAsync(
                broken, new ProjectImportOptions(), Guid.NewGuid, CancellationToken.None));

            Assert.Null(await new ProjectRepository(Factory).GetBySlugAsync("broken-import", CancellationToken.None));
        }

        [LocalPostgresFact]
        public async Task ExportOfAMissingProjectIsNull()
        {
            Assert.Null(await new ProjectSnapshotReader(Factory).LoadAsync("no-such-project", CancellationToken.None));
        }
    }
}
