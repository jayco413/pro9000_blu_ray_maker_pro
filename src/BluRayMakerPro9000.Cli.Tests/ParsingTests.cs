using System.Text.Json;
using BluRayMakerPro9000.AppSupport.Configuration;

namespace BluRayMakerPro9000.Cli.Tests
{
    public class ParsingTests
    {
        [Theory]
        [InlineData("frobnicate")]
        [InlineData("project", "show")]
        [InlineData("project", "create", "--slug", "x")]
        [InlineData("asset", "add", "--project", "sample-disc", "--path", "a.dv", "--kind", "film")]
        [InlineData("title", "add", "--project", "sample-disc", "--name", "Harbor Lights", "--start", "00:01")]
        [InlineData("title", "add", "--project", "sample-disc", "--name", "Harbor Lights", "--year", "nineteen")]
        [InlineData("chapter", "add", "--project", "sample-disc", "--title", "01", "--name", "Opening")]
        public async Task MalformedCommandLinesAreUsageErrorsWithoutLoadingSettings(params string[] args)
        {
            CliHarness cli = new();

            int exitCode = await cli.RunAsync(args);

            Assert.Equal(ExitCodes.UsageError, exitCode);
            Assert.Equal(0, cli.SettingsLoads);
            Assert.Contains("bdmaker: usage:", cli.Error.ToString(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task HelpListsTheVerbs()
        {
            CliHarness cli = new();

            int exitCode = await cli.RunAsync("--help");

            Assert.Equal(ExitCodes.Success, exitCode);
            foreach (string verb in new[] { "doctor", "db", "project", "asset", "title", "chapter", "validate" })
            {
                Assert.Contains(verb, cli.Out.ToString(), StringComparison.Ordinal);
            }
        }

        [Fact]
        public async Task AMalformedTimecodeIsAUsageError()
        {
            CliHarness cli = new();
            cli.Secrets.Secrets["bdmaker-cli-tests-target"] = "fake";

            int exitCode = await cli.RunAsync("chapter", "add", "--project", "sample-disc", "--title", "01", "--name", "Opening", "--start", "1:2:3:4:5");

            Assert.Equal(ExitCodes.UsageError, exitCode);
        }

        [Fact]
        public async Task MissingConfigurationIsAnEnvironmentError()
        {
            CliHarness cli = new() { SettingsError = new StudioConfigurationException("DOTNET_ENVIRONMENT is not set.") };

            int exitCode = await cli.RunAsync("db", "status");

            Assert.Equal(ExitCodes.EnvironmentMissing, exitCode);
            Assert.Contains("DOTNET_ENVIRONMENT is not set.", cli.Error.ToString(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task AMissingCredentialIsAnEnvironmentErrorNamingTheTarget()
        {
            CliHarness cli = new();

            int exitCode = await cli.RunAsync("project", "list", "--json");

            Assert.Equal(ExitCodes.EnvironmentMissing, exitCode);
            using JsonDocument json = JsonDocument.Parse(cli.Out.ToString());
            Assert.False(json.RootElement.GetProperty("ok").GetBoolean());
            Assert.Contains("bdmaker-cli-tests-target", json.RootElement.GetProperty("error").GetString(), StringComparison.Ordinal);
        }

        [Fact]
        public async Task DoctorJsonIsOneParseableDocumentAndADatabaseFailureExitsFour()
        {
            CliHarness cli = new();
            cli.Settings = CliHarness.Development() with
            {
                Tools = new ToolOptions { Ffmpeg = "C:/t/ffmpeg.exe", Ffprobe = "C:/t/ffprobe.exe", TsMuxer = "C:/t/tsMuxeR.exe" },
            };
            cli.Files.Files.UnionWith(["C:/t/ffmpeg.exe", "C:/t/ffprobe.exe", "C:/t/tsMuxeR.exe"]);

            int exitCode = await cli.RunAsync("doctor", "--json");

            Assert.Equal(ExitCodes.DatabaseError, exitCode);
            using JsonDocument json = JsonDocument.Parse(cli.Out.ToString());
            Assert.Equal(4, json.RootElement.GetProperty("exitCode").GetInt32());
            Assert.Contains(
                json.RootElement.GetProperty("checks").EnumerateArray(),
                check => check.GetProperty("name").GetString() == "database credential" && check.GetProperty("status").GetString() == "failed");
        }
    }
}
