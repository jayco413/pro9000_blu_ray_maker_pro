using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Tests.Fakes;

namespace BluRayMakerPro9000.AppSupport.Tests
{
    public class ConfigurationTests
    {
        private const string BaseJson = """
            { "StudioDatabase": { "Host": "localhost", "Port": 5432, "RequireTls": true, "Schema": "studio" },
              "MediaRoots": { "ReadOnly": [ "S:/", "T:/Archive" ] },
              "Tools": { "WslCommands": [ "x264" ] } }
            """;

        private const string DevelopmentJson = """
            { "StudioDatabase": { "Database": "bdmaker_dev", "Username": "bdmaker_dev", "CredentialTarget": "bdmaker-dev-db" } }
            """;

        [Fact]
        public void TheEnvironmentMustBeSelected()
        {
            StudioConfigurationException exception = Assert.Throws<StudioConfigurationException>(() => StudioEnvironment.Resolve(new FakeEnvironment()));

            Assert.Contains("BDMAKER_ENVIRONMENT is not set (nor DOTNET_ENVIRONMENT)", exception.Message, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("development", "Development")]
        [InlineData("LocalDevelopment", "LocalDevelopment")]
        [InlineData(" Production ", "Production")]
        public void KnownEnvironmentsResolveToTheirCanonicalName(string value, string expected)
        {
            FakeEnvironment environment = new();
            environment.Variables["DOTNET_ENVIRONMENT"] = value;

            Assert.Equal(expected, StudioEnvironment.Resolve(environment));
        }

        [Fact]
        public void TheProductVariableSelectsTheEnvironmentWhenDotnetEnvironmentIsNotSet()
        {
            FakeEnvironment environment = new();
            environment.Variables["BDMAKER_ENVIRONMENT"] = "development";

            Assert.Equal("Development", StudioEnvironment.Resolve(environment));
        }

        [Fact]
        public void DotnetEnvironmentWinsOverTheProductVariable()
        {
            FakeEnvironment environment = new();
            environment.Variables["BDMAKER_ENVIRONMENT"] = "Development";
            environment.Variables["DOTNET_ENVIRONMENT"] = "Production";

            Assert.Equal("Production", StudioEnvironment.Resolve(environment));
        }

        [Fact]
        public void AnUnknownProductVariableIsRefusedByName()
        {
            FakeEnvironment environment = new();
            environment.Variables["BDMAKER_ENVIRONMENT"] = "Prod";

            StudioConfigurationException exception = Assert.Throws<StudioConfigurationException>(() => StudioEnvironment.Resolve(environment));

            Assert.StartsWith("BDMAKER_ENVIRONMENT='Prod'", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void UnknownEnvironmentsAreRefused()
        {
            FakeEnvironment environment = new();
            environment.Variables["DOTNET_ENVIRONMENT"] = "Prod";

            Assert.Throws<StudioConfigurationException>(() => StudioEnvironment.Resolve(environment));
        }

        [Fact]
        public void LoaderLayersEnvironmentFileOverBaseFile()
        {
            using TempFolder app = AppFolder();
            FakeEnvironment environment = Environment("Development");

            StudioSettings settings = StudioConfigurationLoader.Load(app.Path, environment, isWindows: true);

            Assert.Equal("Development", settings.EnvironmentName);
            Assert.Equal("bdmaker_dev", settings.Database.Database);
            Assert.Equal("studio", settings.Database.Schema);
            Assert.True(settings.Database.RequireTls);
            Assert.Equal(["S:/", "T:/Archive"], settings.MediaRoots.ReadOnly);
            Assert.Equal(["x264"], settings.Tools.WslCommands);
            Assert.Empty(settings.Database.Validate());
            Assert.Null(settings.OverrideDirectory);
            Assert.Empty(settings.OverrideFiles);
        }

        [Fact]
        public void LoaderRequiresTheEnvironmentFile()
        {
            using TempFolder app = new();
            File.WriteAllText(System.IO.Path.Combine(app.Path, "appsettings.json"), "{}");
            FakeEnvironment environment = Environment("Test");

            StudioConfigurationException exception = Assert.Throws<StudioConfigurationException>(() => StudioConfigurationLoader.Load(app.Path, environment));

            Assert.Contains("appsettings.Test.json", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void TheConfigDirOverridesTheShippedFilesAndEnvironmentVariablesOverrideBoth()
        {
            using TempFolder app = AppFolder();
            using TempFolder overrides = new();
            File.WriteAllText(System.IO.Path.Combine(overrides.Path, "appsettings.json"), """
                { "StudioDatabase": { "Host": "db.example.test", "Schema": "from_override" }, "MediaRoots": { "ReadOnly": [ "Q:/" ] } }
                """);
            File.WriteAllText(System.IO.Path.Combine(overrides.Path, "appsettings.Development.json"), """
                { "StudioDatabase": { "Database": "override_dev" } }
                """);
            File.WriteAllText(System.IO.Path.Combine(overrides.Path, "appsettings.Production.json"), """
                { "StudioDatabase": { "Database": "never_loaded" } }
                """);
            FakeEnvironment environment = Environment("Development");
            environment.Variables[StudioConfigurationLoader.ConfigDirectoryVariable] = overrides.Path;
            const string SchemaVariable = "BDMAKER_StudioDatabase__Schema";
            System.Environment.SetEnvironmentVariable(SchemaVariable, "from_variable");
            try
            {
                StudioSettings settings = StudioConfigurationLoader.Load(app.Path, environment, isWindows: true);

                Assert.Equal("db.example.test", settings.Database.Host);
                Assert.Equal("override_dev", settings.Database.Database);
                Assert.Equal("bdmaker_dev", settings.Database.Username);
                Assert.Equal("from_variable", settings.Database.Schema);
                Assert.Equal(["Q:/", "T:/Archive"], settings.MediaRoots.ReadOnly);
                Assert.Equal(System.IO.Path.GetFullPath(overrides.Path), settings.OverrideDirectory);
                Assert.Equal(
                    [System.IO.Path.Combine(overrides.Path, "appsettings.json"), System.IO.Path.Combine(overrides.Path, "appsettings.Development.json")],
                    settings.OverrideFiles);
            }
            finally
            {
                System.Environment.SetEnvironmentVariable(SchemaVariable, null);
            }
        }

        [Fact]
        public void AConfigDirThatDoesNotExistIsAClearError()
        {
            using TempFolder app = AppFolder();
            FakeEnvironment environment = Environment("Development");
            string missing = System.IO.Path.Combine(app.Path, "no-such-folder");
            environment.Variables[StudioConfigurationLoader.ConfigDirectoryVariable] = missing;

            StudioConfigurationException exception = Assert.Throws<StudioConfigurationException>(
                () => StudioConfigurationLoader.Load(app.Path, environment, isWindows: true));

            Assert.Contains("BDMAKER_CONFIG_DIR", exception.Message, StringComparison.Ordinal);
            Assert.Contains(missing, exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void WithoutConfigDirThePerUserFolderIsUsedAndMayHoldOnlyTheEnvironmentFile()
        {
            using TempFolder app = AppFolder();
            using TempFolder appData = new();
            string userFolder = System.IO.Path.Combine(appData.Path, StudioUserDirectories.ApplicationFolderName);
            Directory.CreateDirectory(userFolder);
            File.WriteAllText(System.IO.Path.Combine(userFolder, "appsettings.Development.json"), """
                { "StudioDatabase": { "Host": "per-user.example.test" } }
                """);
            FakeEnvironment environment = Environment("Development");
            environment.Variables["APPDATA"] = appData.Path;

            StudioSettings settings = StudioConfigurationLoader.Load(app.Path, environment, isWindows: true);

            Assert.Equal("per-user.example.test", settings.Database.Host);
            Assert.Equal(userFolder, settings.OverrideDirectory);
            Assert.Equal([System.IO.Path.Combine(userFolder, "appsettings.Development.json")], settings.OverrideFiles);
        }

        [Fact]
        public void AMissingPerUserFolderIsNotAnError()
        {
            using TempFolder app = AppFolder();
            FakeEnvironment environment = Environment("Development");
            environment.Variables["HOME"] = System.IO.Path.Combine(app.Path, "home");

            StudioSettings settings = StudioConfigurationLoader.Load(app.Path, environment, isWindows: false);

            Assert.Equal(System.IO.Path.Combine(app.Path, "home", ".config", "BluRayMakerPro9000"), settings.OverrideDirectory);
            Assert.Empty(settings.OverrideFiles);
            Assert.Equal("localhost", settings.Database.Host);
        }

        [Fact]
        public void EmptyWorkspacesDefaultToThePerUserDataFolderAndConfiguredOnesAreKept()
        {
            using TempFolder app = AppFolder();
            FakeEnvironment environment = Environment("Development");
            environment.Variables["LOCALAPPDATA"] = "X:/Profile/AppData/Local";

            StudioSettings settings = StudioConfigurationLoader.Load(app.Path, environment, isWindows: true);

            string data = System.IO.Path.Combine("X:/Profile/AppData/Local", "BluRayMakerPro9000");
            Assert.Equal(System.IO.Path.Combine(data, "media"), settings.Workspace.MediaRoot);
            Assert.Equal(System.IO.Path.Combine(data, "work"), settings.Workspace.OperationalRoot);

            WorkspaceOptions configured = new() { MediaRoot = "W:/media", OperationalRoot = string.Empty };
            StudioConfigurationLoader.ApplyWorkspaceDefaults(configured, "/data");
            Assert.Equal("W:/media", configured.MediaRoot);
            Assert.Equal(System.IO.Path.Combine("/data", "work"), configured.OperationalRoot);

            WorkspaceOptions unknown = new();
            StudioConfigurationLoader.ApplyWorkspaceDefaults(unknown, null);
            Assert.Equal(string.Empty, unknown.MediaRoot);
        }

        [Fact]
        public void PerUserFoldersFollowWindowsAndXdgConventions()
        {
            FakeEnvironment windows = new();
            windows.Variables["APPDATA"] = "X:/Profile/AppData/Roaming";
            windows.Variables["LOCALAPPDATA"] = "X:/Profile/AppData/Local";
            Assert.Equal(System.IO.Path.Combine("X:/Profile/AppData/Roaming", "BluRayMakerPro9000"), StudioUserDirectories.ConfigurationDirectory(windows, isWindows: true));
            Assert.Equal(System.IO.Path.Combine("X:/Profile/AppData/Local", "BluRayMakerPro9000"), StudioUserDirectories.DataDirectory(windows, isWindows: true));
            Assert.Null(StudioUserDirectories.ConfigurationDirectory(new FakeEnvironment(), isWindows: true));

            FakeEnvironment xdg = new();
            xdg.Variables["HOME"] = "/home/someone";
            xdg.Variables["XDG_CONFIG_HOME"] = "/xdg/config";
            Assert.Equal(System.IO.Path.Combine("/xdg/config", "BluRayMakerPro9000"), StudioUserDirectories.ConfigurationDirectory(xdg, isWindows: false));
            Assert.Equal(System.IO.Path.Combine("/home/someone", ".local", "share", "BluRayMakerPro9000"), StudioUserDirectories.DataDirectory(xdg, isWindows: false));

            xdg.Variables["XDG_CONFIG_HOME"] = "relative/is/ignored";
            Assert.Equal(System.IO.Path.Combine("/home/someone", ".config", "BluRayMakerPro9000"), StudioUserDirectories.ConfigurationDirectory(xdg, isWindows: false));
            Assert.Null(StudioUserDirectories.DataDirectory(new FakeEnvironment(), isWindows: false));
        }

        [Fact]
        public void MissingDatabaseSettingsAreNamed()
        {
            IReadOnlyList<string> problems = new StudioDatabaseOptions { Port = 0 }.Validate();

            Assert.Contains("StudioDatabase:Host must be configured.", problems);
            Assert.Contains("StudioDatabase:CredentialTarget must be configured.", problems);
            Assert.Contains("StudioDatabase:Port must be a TCP port.", problems);
        }

        private static FakeEnvironment Environment(string name)
        {
            FakeEnvironment environment = new();
            environment.Variables["DOTNET_ENVIRONMENT"] = name;
            return environment;
        }

        private static TempFolder AppFolder()
        {
            TempFolder folder = new();
            File.WriteAllText(System.IO.Path.Combine(folder.Path, "appsettings.json"), BaseJson);
            File.WriteAllText(System.IO.Path.Combine(folder.Path, "appsettings.Development.json"), DevelopmentJson);
            return folder;
        }
    }
}
