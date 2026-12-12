using BluRayMakerPro9000.Data.Postgres.Deployment;
using BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure;
using Npgsql;

namespace BluRayMakerPro9000.Data.Postgres.Tests
{
    [Collection(LocalPostgresCollection.Name)]
    public class SchemaDeploymentIntegrationTests
    {
        private readonly LocalPostgresDatabase _database;

        public SchemaDeploymentIntegrationTests(LocalPostgresDatabase database)
        {
            _database = database;
        }

        [LocalPostgresFact]
        public async Task FirstDeploymentAppliedEveryPartialAndTheSchemaIsCurrent()
        {
            Assert.Equal(StudioPartials.ListNames(StudioPartials.DefaultDirectory), _database.Deployment!.AppliedPartials);
            Assert.True(_database.Deployment.CreatedSchema);

            StudioSchemaStatus status = await new StudioSchemaStatusReader().ReadAsync(_database.ConnectionString, StudioPartials.DefaultDirectory, CancellationToken.None);

            Assert.True(status.IsCurrent);
            Assert.Empty(status.PendingPartials);
            Assert.Contains("project", status.Tables);
            Assert.Contains("validation_result", status.Tables);
            Assert.Equal("bdstudio_test", status.CurrentUser);
            Assert.DoesNotContain("Password", status.Target, StringComparison.OrdinalIgnoreCase);
        }

        [LocalPostgresFact]
        public async Task SecondDeploymentAppliesNothing()
        {
            StudioSchemaDeploymentResult result = await new StudioSchemaDeployer().DeployAsync(
                new StudioSchemaDeployment { ConnectionString = _database.DatabaseConnectionString, SchemaName = LocalPostgresDatabase.SchemaName },
                CancellationToken.None);

            Assert.Empty(result.AppliedPartials);
            Assert.False(result.CreatedSchema);
            Assert.Equal(4, result.SkippedPartials.Count);
        }

        [LocalPostgresFact]
        public async Task EveryPartialIsRerunnableAgainstAnExistingSchema()
        {
            // Partials promise to be re-runnable (IF NOT EXISTS / CREATE OR REPLACE); run each again directly.
            await using NpgsqlConnection connection = new(_database.ConnectionString);
            await connection.OpenAsync();
            foreach (string path in Directory.GetFiles(StudioPartials.DefaultDirectory, "*.sql").Order(StringComparer.Ordinal))
            {
                await using NpgsqlCommand command = new(await File.ReadAllTextAsync(path), connection);
                await command.ExecuteNonQueryAsync();
            }
        }

        [LocalPostgresFact]
        public async Task TheGuardPartialRefusesPublic()
        {
            string connectionString = new NpgsqlConnectionStringBuilder(_database.DatabaseConnectionString) { SearchPath = "public" }.ConnectionString;
            await using NpgsqlConnection connection = new(connectionString);
            await connection.OpenAsync();
            string guard = await File.ReadAllTextAsync(Path.Combine(StudioPartials.DefaultDirectory, "001_guard_target_schema.sql"));
            await using NpgsqlCommand command = new(guard, connection);

            PostgresException exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());

            Assert.Equal("BS002", exception.SqlState);
        }

        [LocalPostgresFact]
        public async Task AnEditedAppliedPartialIsRefused()
        {
            string partials = Directory.CreateTempSubdirectory("bdmaker-partials-").FullName;
            try
            {
                foreach (string file in Directory.GetFiles(StudioPartials.DefaultDirectory, "*.sql"))
                {
                    File.Copy(file, Path.Combine(partials, Path.GetFileName(file)));
                }

                StudioSchemaDeployment deployment = new()
                {
                    ConnectionString = _database.DatabaseConnectionString,
                    SchemaName = "studio_edit_check",
                    PartialsDirectory = partials,
                };
                await new StudioSchemaDeployer().DeployAsync(deployment, CancellationToken.None);
                await File.AppendAllTextAsync(Path.Combine(partials, "010_tables.sql"), "\n-- an edit after deployment\n");

                StudioSchemaException exception = await Assert.ThrowsAsync<StudioSchemaException>(
                    () => new StudioSchemaDeployer().DeployAsync(deployment, CancellationToken.None));
                Assert.Contains("010_tables.sql", exception.Message, StringComparison.Ordinal);

                StudioSchemaStatus status = await new StudioSchemaStatusReader().ReadAsync(
                    new NpgsqlConnectionStringBuilder(_database.DatabaseConnectionString) { SearchPath = "studio_edit_check" }.ConnectionString,
                    partials,
                    CancellationToken.None);
                Assert.Equal(["010_tables.sql"], status.EditedPartials);
                Assert.False(status.IsCurrent);
            }
            finally
            {
                Directory.Delete(partials, true);
            }
        }

        [LocalPostgresFact]
        public async Task StatusOfAMissingSchemaListsEveryPartialAsPending()
        {
            string connectionString = new NpgsqlConnectionStringBuilder(_database.DatabaseConnectionString) { SearchPath = "studio_absent" }.ConnectionString;

            StudioSchemaStatus status = await new StudioSchemaStatusReader().ReadAsync(connectionString, StudioPartials.DefaultDirectory, CancellationToken.None);

            Assert.False(status.SchemaExists);
            Assert.Equal(4, status.PendingPartials.Count);
            Assert.Null(status.ProjectCount);
        }
    }
}
