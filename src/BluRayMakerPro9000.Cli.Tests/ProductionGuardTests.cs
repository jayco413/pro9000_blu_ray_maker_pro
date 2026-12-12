namespace BluRayMakerPro9000.Cli.Tests
{
    public class ProductionGuardTests
    {
        public static TheoryData<string[]> WriteVerbs => new()
        {
            new[] { "db", "deploy" },
            new[] { "project", "create", "--slug", "sample-disc", "--title", "x" },
            new[] { "project", "import", "--file", "p.json" },
            new[] { "asset", "add", "--project", "sample-disc", "--path", "a.dv" },
            new[] { "title", "add", "--project", "sample-disc", "--name", "Harbor Lights" },
            new[] { "chapter", "add", "--project", "sample-disc", "--title", "01", "--name", "Opening", "--start", "0" },
        };

        [Theory]
        [MemberData(nameof(WriteVerbs))]
        public async Task WritesToTheProductionDatabaseOutsideProductionAreRefusedBeforeTheCredentialIsRead(string[] args)
        {
            CliHarness cli = new() { Settings = CliHarness.For("Development", "bdmaker") };
            cli.Secrets.Secrets["bdmaker-cli-tests-target"] = "fake";

            int exitCode = await cli.RunAsync([.. args, "--confirm-database", "bdmaker"]);

            Assert.Equal(ExitCodes.UsageError, exitCode);
            Assert.Contains("Refusing to write the production database 'bdmaker'", cli.Error.ToString(), StringComparison.Ordinal);
        }

        [Theory]
        [MemberData(nameof(WriteVerbs))]
        public async Task ProductionWritesNeedConfirmDatabase(string[] args)
        {
            CliHarness cli = new() { Settings = CliHarness.For("Production", "bdmaker") };

            int exitCode = await cli.RunAsync(args);

            Assert.Equal(ExitCodes.UsageError, exitCode);
            Assert.Contains("without --confirm-database bdmaker", cli.Error.ToString(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task AWrongConfirmationIsRefused()
        {
            CliHarness cli = new() { Settings = CliHarness.For("Production", "bdmaker") };

            int exitCode = await cli.RunAsync("db", "deploy", "--confirm-database", "bdmaker_dev");

            Assert.Equal(ExitCodes.UsageError, exitCode);
        }

        [Fact]
        public async Task AConfirmedProductionDeployPassesTheGuardAndStopsAtTheMissingCredential()
        {
            CliHarness cli = new() { Settings = CliHarness.For("Production", "bdmaker") };

            int exitCode = await cli.RunAsync("db", "deploy", "--confirm-database", "bdmaker");

            Assert.Equal(ExitCodes.EnvironmentMissing, exitCode);
            Assert.DoesNotContain("Refusing", cli.Error.ToString(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task ReadOnlyVerbsDoNotNeedConfirmation()
        {
            CliHarness cli = new() { Settings = CliHarness.For("Production", "bdmaker") };

            int exitCode = await cli.RunAsync("db", "status");

            Assert.Equal(ExitCodes.EnvironmentMissing, exitCode);
            Assert.DoesNotContain("Refusing", cli.Error.ToString(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task DevelopmentWritesNeedNoConfirmation()
        {
            CliHarness cli = new();

            int exitCode = await cli.RunAsync("db", "deploy");

            Assert.Equal(ExitCodes.EnvironmentMissing, exitCode);
            Assert.DoesNotContain("Refusing", cli.Error.ToString(), StringComparison.Ordinal);
        }
    }
}
