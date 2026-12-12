using BluRayMakerPro9000.Data.Postgres.Connection;
using BluRayMakerPro9000.Data.Postgres.Deployment;
using BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure;

namespace BluRayMakerPro9000.Data.Postgres.Tests
{
    public class ConnectionTests
    {
        private const string Sample = "Host=db.example;Port=5432;Database=d;Username=u;Password=not-a-real-secret;Search Path=studio;Options=-c bluray_studio.actor=a@b:cli";

        [Fact]
        public void DescriptionsNeverContainThePassword()
        {
            string description = StudioConnectionStrings.Describe(Sample);

            Assert.DoesNotContain("not-a-real-secret", description, StringComparison.Ordinal);
            Assert.Equal("postgresql://u@db.example:5432/d (schema studio)", description);
        }

        [Fact]
        public void DeploymentStringKeepsTheActorAndAddsTheEditorRole()
        {
            string deployment = StudioConnectionStrings.ForDeployment(Sample, "studio_x", "bdmaker_editor");
            Npgsql.NpgsqlConnectionStringBuilder builder = new(deployment);

            Assert.Equal("studio_x", builder.SearchPath);
            Assert.Equal("-c bluray_studio.actor=a@b:cli -c bluray_studio.editor_role=bdmaker_editor", builder.Options);
        }

        [Theory]
        [InlineData("studio", true)]
        [InlineData("studio_test_1", true)]
        [InlineData("Studio", false)]
        [InlineData("studio;drop", false)]
        [InlineData("1studio", false)]
        [InlineData("", false)]
        public void OnlySafeIdentifiersAreAccepted(string name, bool safe)
        {
            if (safe)
            {
                Assert.Equal(name, StudioIdentifiers.RequireSafe(name, "x"));
            }
            else
            {
                Assert.Throws<ArgumentException>(() => StudioIdentifiers.RequireSafe(name, "x"));
            }
        }

        [Theory]
        [InlineData("Host=h;Database=d;Username=u")]
        [InlineData("Host=h;Database=d;Username=u;Search Path=public")]
        public void FactoryRefusesAMissingOrPublicSchema(string connectionString)
        {
            Assert.Throws<ArgumentException>(() => new StudioDatabaseConnectionFactory(connectionString));
        }

        [Fact]
        public async Task DeployerRefusesPublicBeforeConnecting()
        {
            StudioSchemaDeployment deployment = new() { ConnectionString = "Host=nowhere.invalid;Database=d;Username=u", SchemaName = "public" };

            await Assert.ThrowsAsync<ArgumentException>(() => new StudioSchemaDeployer().DeployAsync(deployment, CancellationToken.None));
        }

        [Theory]
        [InlineData("Host=db.example.test;Database=bdmaker_dev;Username=x")]
        [InlineData("Host=db-server;Database=postgres;Username=x")]
        [InlineData("Host=127.0.0.1,db.example.test;Database=postgres;Username=x")]
        public void IntegrationTestsRefuseNonLoopbackHosts(string connectionString)
        {
            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => LocalPostgresServer.RequireLoopback(connectionString));

            Assert.Contains("loopback", exception.Message, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("Host=127.0.0.1;Database=postgres;Username=x")]
        [InlineData("Host=localhost;Database=postgres;Username=x")]
        [InlineData("Host=::1;Database=postgres;Username=x")]
        public void IntegrationTestsAcceptLoopbackHosts(string connectionString)
        {
            LocalPostgresServer.RequireLoopback(connectionString);
        }

        [Fact]
        public void PartialHashesIgnoreLineEndings()
        {
            string lf = Directory.CreateTempSubdirectory("bdmaker-partials-").FullName;
            string crlf = Directory.CreateTempSubdirectory("bdmaker-partials-").FullName;
            try
            {
                File.WriteAllText(Path.Combine(lf, "001_a.sql"), "SELECT 1;\nSELECT 2;\n");
                File.WriteAllText(Path.Combine(crlf, "001_a.sql"), "SELECT 1;\r\nSELECT 2;\r\n");

                Assert.Equal(StudioPartials.ListHashes(lf)["001_a.sql"], StudioPartials.ListHashes(crlf)["001_a.sql"]);
            }
            finally
            {
                Directory.Delete(lf, true);
                Directory.Delete(crlf, true);
            }
        }

        [Fact]
        public void TheShippedPartialsAreCopiedBesideTheAssembly()
        {
            Assert.Equal(
                ["001_guard_target_schema.sql", "010_tables.sql", "020_audit_triggers.sql", "090_grants.sql"],
                StudioPartials.ListNames(StudioPartials.DefaultDirectory));
        }
    }
}
