using System.Globalization;
using System.Net;
using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Credentials;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.AppSupport.Environment;
using BluRayMakerPro9000.Data.Postgres.Deployment;
using BluRayMakerPro9000.Shell;
using Npgsql;

[assembly: AssemblyFixture(typeof(BluRayMakerPro9000.Ui.Tests.ProjectTestDatabase))]

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>
    /// A throwaway database on the loopback test PostgreSQL (WSL, 127.0.0.1:5432, role <c>bdstudio_test</c>, trust
    /// authentication; <c>scripts/wsl/setup-local-test-postgres.sh</c>) with the studio schema deployed, created once per
    /// run and dropped at the end. Any host other than loopback is refused, so these tests can never reach the dev or
    /// production databases. Override the server with <c>BDMAKER_TEST_POSTGRES</c> (a loopback connection string).
    /// </summary>
    public sealed class ProjectTestDatabase : IAsyncLifetime
    {
        /// <summary>The environment variable that overrides the server.</summary>
        public const string EnvironmentVariable = "BDMAKER_TEST_POSTGRES";

        /// <summary>The schema the studio tables are deployed into.</summary>
        public const string SchemaName = "studio_test";

        private const string DefaultConnectionString = "Host=127.0.0.1;Port=5432;Username=bdstudio_test;Database=postgres;Timeout=3;Pooling=false";
        private string? _admin;
        private int _projects;

        /// <summary>Gets the database name.</summary>
        public string DatabaseName { get; } = string.Create(CultureInfo.InvariantCulture, $"bdmaker_ui_test_{DateTime.UtcNow:yyyyMMddHHmmss}_{Random.Shared.Next(100000, 999999)}");

        /// <summary>Gets why the database tests cannot run, or null when the server answered.</summary>
        public string? SkipReason { get; private set; }

        /// <summary>Gets the server's host, port and role.</summary>
        public NpgsqlConnectionStringBuilder Server { get; private set; } = new(DefaultConnectionString);

        /// <inheritdoc />
        public async ValueTask InitializeAsync()
        {
            string admin = Environment.GetEnvironmentVariable(EnvironmentVariable) is { Length: > 0 } configured ? configured : DefaultConnectionString;
            RequireLoopback(admin);
            Server = new NpgsqlConnectionStringBuilder(admin);
            try
            {
                await using NpgsqlConnection connection = new(admin);
                await connection.OpenAsync();
                await using NpgsqlCommand create = new($"CREATE DATABASE {DatabaseName}", connection);
                await create.ExecuteNonQueryAsync();
            }
            catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException or TimeoutException)
            {
                SkipReason = $"The loopback test PostgreSQL at {Server.Host}:{Server.Port} is not reachable ({ex.GetType().Name}: {ex.Message}). "
                    + "Start it with: wsl -d Ubuntu -u root -- bash scripts/wsl/setup-local-test-postgres.sh (and keep a WSL process running).";
                return;
            }

            _admin = admin;
            string database = new NpgsqlConnectionStringBuilder(admin) { Database = DatabaseName }.ConnectionString;
            await new StudioSchemaDeployer().DeployAsync(new StudioSchemaDeployment { ConnectionString = database, SchemaName = SchemaName }, CancellationToken.None);
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (_admin is null)
            {
                return;
            }

            await using NpgsqlConnection connection = new(_admin);
            await connection.OpenAsync();
            await using NpgsqlCommand drop = new($"DROP DATABASE IF EXISTS {DatabaseName} WITH (FORCE)", connection);
            await drop.ExecuteNonQueryAsync();
        }

        /// <summary>Skips the calling test (with the reason) when the server is not reachable.</summary>
        public void RequireServer() => Assert.SkipWhen(SkipReason is not null, SkipReason ?? string.Empty);

        /// <summary>A unique project slug for one test.</summary>
        public string NewSlug(string stem) => string.Create(CultureInfo.InvariantCulture, $"{stem}-{Interlocked.Increment(ref _projects)}");

        /// <summary>
        /// A studio session whose database services point at this test database (loopback, no TLS, no password: the test
        /// role uses trust authentication on 127.0.0.1 only).
        /// </summary>
        internal StudioSession CreateSession()
        {
            RequireServer();
            StudioSettings settings = new()
            {
                EnvironmentName = "UiTest",
                Database = new StudioDatabaseOptions
                {
                    Host = Server.Host!,
                    Port = Server.Port,
                    Database = DatabaseName,
                    Username = Server.Username!,
                    Schema = SchemaName,
                    CredentialTarget = "bdmaker-ui-tests-no-password",
                    RequireTls = false,
                },
                Workspace = new WorkspaceOptions { MediaRoot = ProjectTestFiles.Folder, OperationalRoot = ProjectTestFiles.Folder },
                MediaRoots = new MediaRootsOptions(),
                Tools = new ToolOptions(),
            };
            RequireLoopback($"Host={settings.Database.Host}");
            return StudioSession.Create(new TestEnvironment(), new NoPassword(), new SystemStudioFileSystem(), new SystemToolRunner(), () => settings);
        }

        private static void RequireLoopback(string connectionString)
        {
            string host = new NpgsqlConnectionStringBuilder(connectionString).Host ?? string.Empty;
            bool loopback = host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || (IPAddress.TryParse(host, out IPAddress? address) && IPAddress.IsLoopback(address));
            if (!loopback || host.Contains(',', StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Refusing to run UI database tests against '{host}': only a loopback test PostgreSQL is allowed.");
            }
        }

        private sealed class NoPassword : ISecretSource
        {
            public string? ReadSecret(string target) => string.Empty;
        }

        private sealed class TestEnvironment : IEnvironmentReader
        {
            public string UserName => "ui-tester";

            public string MachineName => "headless";

            public string? GetVariable(string name) => null;

            public string ExpandVariables(string text) => text;
        }
    }
}
