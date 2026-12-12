using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Tests.Fakes;
using BluRayMakerPro9000.Cli;
using BluRayMakerPro9000.Cli.Infrastructure;

namespace BluRayMakerPro9000.Cli.Tests
{
    /// <summary>
    /// Runs bdmaker in-process against fakes. The database host is a closed loopback port, so a test that reached
    /// the database would fail loudly instead of touching a real server.
    /// </summary>
    internal sealed class CliHarness
    {
        public StringWriter Out { get; } = new();

        public StringWriter Error { get; } = new();

        public FakeSecrets Secrets { get; } = new();

        public FakeFileSystem Files { get; } = new();

        public FakeToolRunner Tools { get; } = new();

        public FakeEnvironment Environment { get; } = new();

        public int SettingsLoads { get; private set; }

        public StudioSettings Settings { get; set; } = Development();

        public Exception? SettingsError { get; set; }

        public async Task<int> RunAsync(params string[] args)
        {
            CliContext context = new()
            {
                Out = Out,
                Error = Error,
                Environment = Environment,
                Secrets = Secrets,
                Files = Files,
                Tools = Tools,
                LoadSettings = () =>
                {
                    SettingsLoads++;
                    return SettingsError is null ? Settings : throw SettingsError;
                },
            };
            return await CliApplication.RunAsync(context, args, CancellationToken.None);
        }

        public static StudioSettings Development() => For("Development", "bdmaker_dev");

        public static StudioSettings For(string environment, string database) => new()
        {
            EnvironmentName = environment,
            Database = new StudioDatabaseOptions
            {
                Host = "127.0.0.1",
                Port = 1,
                Database = database,
                Username = "nobody",
                Schema = "studio",
                CredentialTarget = "bdmaker-cli-tests-target",
            },
            Workspace = new WorkspaceOptions { MediaRoot = "C:/ws/media", OperationalRoot = "C:/ws/ops" },
            MediaRoots = new MediaRootsOptions { ReadOnly = ["S:/", "T:/Archive"] },
            Tools = new ToolOptions(),
        };
    }
}
