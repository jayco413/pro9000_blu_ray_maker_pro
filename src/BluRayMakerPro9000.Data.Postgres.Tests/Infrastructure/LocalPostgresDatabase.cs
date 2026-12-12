using System.Globalization;
using BluRayMakerPro9000.Data.Postgres.Connection;
using BluRayMakerPro9000.Data.Postgres.Deployment;
using Npgsql;

namespace BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure
{
    /// <summary>
    /// One throwaway database per test run on the local server, with the studio schema deployed into
    /// <see cref="SchemaName"/> through the real deployer; dropped when the run ends.
    /// </summary>
    public sealed class LocalPostgresDatabase : IAsyncLifetime
    {
        public const string SchemaName = "studio_test";

        public const string Actor = "tester@local:test";

        private string? _adminConnectionString;

        public string DatabaseName { get; } = string.Create(
            CultureInfo.InvariantCulture,
            $"bdstudio_test_{DateTime.UtcNow:yyyyMMddHHmmss}_{Random.Shared.Next(100000, 999999)}");

        /// <summary>Gets a connection string to the test database without a search path.</summary>
        public string DatabaseConnectionString { get; private set; } = string.Empty;

        /// <summary>Gets the studio connection string: search path = <see cref="SchemaName"/>, actor set.</summary>
        public string ConnectionString { get; private set; } = string.Empty;

        public StudioSchemaDeploymentResult? Deployment { get; private set; }

        public async Task InitializeAsync()
        {
            if (LocalPostgresServer.SkipReason is not null)
            {
                return;
            }

            _adminConnectionString = LocalPostgresServer.AdminConnectionString();
            await using (NpgsqlConnection admin = new(_adminConnectionString))
            {
                await admin.OpenAsync();
                await using NpgsqlCommand create = new($"CREATE DATABASE {StudioIdentifiers.RequireSafe(DatabaseName, "database")}", admin);
                await create.ExecuteNonQueryAsync();
            }

            DatabaseConnectionString = new NpgsqlConnectionStringBuilder(_adminConnectionString)
            {
                Database = DatabaseName,
                Options = $"-c bluray_studio.actor={Actor}",
                IncludeErrorDetail = true,
            }.ConnectionString;
            LocalPostgresServer.RequireLoopback(DatabaseConnectionString);
            ConnectionString = new NpgsqlConnectionStringBuilder(DatabaseConnectionString) { SearchPath = SchemaName }.ConnectionString;
            Deployment = await new StudioSchemaDeployer().DeployAsync(
                new StudioSchemaDeployment { ConnectionString = DatabaseConnectionString, SchemaName = SchemaName },
                CancellationToken.None);
        }

        public async Task DisposeAsync()
        {
            if (_adminConnectionString is null)
            {
                return;
            }

            await using NpgsqlConnection admin = new(_adminConnectionString);
            await admin.OpenAsync();
            await using NpgsqlCommand drop = new($"DROP DATABASE IF EXISTS {DatabaseName} WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
