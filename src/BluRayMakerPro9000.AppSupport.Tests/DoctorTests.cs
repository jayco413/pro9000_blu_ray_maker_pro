using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.AppSupport.Tests.Fakes;
using BluRayMakerPro9000.Data.Postgres.Deployment;

namespace BluRayMakerPro9000.AppSupport.Tests
{
    public class DoctorTests
    {
        private const string Ffmpeg = "C:/tools/ffmpeg.exe";
        private const string Ffprobe = "C:/tools/ffprobe.exe";
        private const string TsMuxer = "C:/tools/tsMuxeR.exe";

        [Fact]
        public async Task AHealthyMachinePassesEveryRequiredCheck()
        {
            (StudioDoctor doctor, _, FakeFileSystem files) = Create();

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            Assert.False(report.HasDatabaseFailure);
            Assert.False(report.HasEnvironmentFailure);
            Assert.Contains(report.Checks, c => c.Name == "tool ffmpeg" && c.Status == DoctorStatus.Ok && c.Detail.StartsWith("tool version 1.0", StringComparison.Ordinal));
            Assert.Contains(report.Checks, c => c.Name == "tool x264" && c.Status == DoctorStatus.Warning);
            Assert.Contains(report.Checks, c => c.Name == "wsl x264" && c.Status == DoctorStatus.Ok);
            Assert.Contains(report.Checks, c => c.Name == "database schema" && c.Status == DoctorStatus.Ok);
            Assert.Equal(["W:/bdmaker/media", "W:/bdmaker/work"], files.Probed);
        }

        [Fact]
        public async Task AMissingRequiredToolIsAnEnvironmentFailure()
        {
            (StudioDoctor doctor, _, FakeFileSystem files) = Create();
            files.Files.Remove(TsMuxer);

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            Assert.True(report.HasEnvironmentFailure);
            Assert.False(report.HasDatabaseFailure);
            DoctorCheck check = Assert.Single(report.Checks, c => c.Name == "tool tsMuxeR");
            Assert.Equal(DoctorStatus.Failed, check.Status);
            Assert.Contains("configured path", check.Detail, StringComparison.Ordinal);
        }

        [Fact]
        public async Task AToolThatExitsNonZeroButRunsIsFoundAndOneThatCannotStartFails()
        {
            (StudioDoctor doctor, FakeToolRunner tools, _) = Create();
            tools.Handler = (file, arguments) => file.EndsWith("tsMuxeR.exe", StringComparison.Ordinal)
                ? new ToolRunResult(-1, "tsMuxeR version 2.7.0\n", string.Empty)
                : file.EndsWith("ffprobe.exe", StringComparison.Ordinal)
                    ? new ToolRunResult(-1, string.Empty, "could not start: access denied", CouldNotRun: true)
                    : new ToolRunResult(0, "/usr/bin/x264\n/usr/bin/xorriso\nindex_dump\nmpls_dump\n", string.Empty);

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            Assert.Contains(report.Checks, c => c.Name == "tool tsMuxeR" && c.Status == DoctorStatus.Ok && c.Detail.StartsWith("tsMuxeR version 2.7.0", StringComparison.Ordinal));
            Assert.Contains(report.Checks, c => c.Name == "tool ffprobe" && c.Status == DoctorStatus.Failed && c.Detail.Contains("access denied", StringComparison.Ordinal));
        }

        [Fact]
        public async Task MissingWslCommandsAndLibblurayToolsAreReported()
        {
            (StudioDoctor doctor, FakeToolRunner tools, _) = Create();
            tools.Handler = (file, arguments) => arguments.Contains("which")
                ? new ToolRunResult(1, "/usr/bin/x264\n", string.Empty)
                : arguments.Contains("ls") ? new ToolRunResult(0, "index_dump\n", string.Empty) : new ToolRunResult(0, "v1\n", string.Empty);

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            Assert.Contains(report.Checks, c => c.Name == "wsl xorriso" && c.Status == DoctorStatus.Failed);
            Assert.Contains(report.Checks, c => c.Name == "wsl libbluray tools" && c.Status == DoctorStatus.Failed && c.Detail.Contains("mpls_dump", StringComparison.Ordinal));
            Assert.Contains(tools.Calls, call => call.File == "wsl.exe" && call.Arguments.SequenceEqual(["-d", "Ubuntu", "--exec", "which", "x264", "xorriso"]));
        }

        [Fact]
        public async Task DatabaseProblemsAreDatabaseFailures()
        {
            (StudioDoctor doctor, _, _) = Create(status: _ => throw new Npgsql.NpgsqlException("Failed to connect to 127.0.0.1:5432"));

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            Assert.True(report.HasDatabaseFailure);
            Assert.Contains(report.Checks, c => c.Name == "database connection" && c.Detail.Contains("Failed to connect", StringComparison.Ordinal));
        }

        [Fact]
        public async Task AMissingCredentialIsReportedWithoutConnecting()
        {
            bool connected = false;
            (StudioDoctor doctor, _, _) = Create(secrets: new FakeSecrets(), status: _ =>
            {
                connected = true;
                return Task.FromResult(Status());
            });

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            Assert.False(connected);
            Assert.Contains(report.Checks, c => c.Name == "database credential" && c.Status == DoctorStatus.Failed);
        }

        [Fact]
        public async Task PendingPartialsAreAWarning()
        {
            (StudioDoctor doctor, _, _) = Create(status: _ => Task.FromResult(Status() with { PendingPartials = ["090_grants.sql"] }));

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            Assert.False(report.HasDatabaseFailure);
            Assert.Contains(report.Checks, c => c.Name == "database schema" && c.Status == DoctorStatus.Warning && c.Detail.Contains("db deploy", StringComparison.Ordinal));
        }

        [Fact]
        public async Task OfflineArchiveDrivesWarnAndAWorkspaceUnderAReadOnlyRootFailsUnprobed()
        {
            StudioSettings settings = Settings() with
            {
                Workspace = new WorkspaceOptions { MediaRoot = "T:/Archive/oops", OperationalRoot = "W:/bdmaker/work" },
            };
            (StudioDoctor doctor, _, FakeFileSystem files) = Create(settings: settings);
            files.Directories.Remove("P:/");

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            Assert.Contains(report.Checks, c => c.Name == "read-only root P:/" && c.Status == DoctorStatus.Warning);
            Assert.Contains(report.Checks, c => c.Name == "workspace MediaRoot" && c.Status == DoctorStatus.Failed && c.Detail.Contains("read-only", StringComparison.Ordinal));
            Assert.DoesNotContain("T:/Archive/oops", files.Probed);
        }

        [Fact]
        public void ToolsResolveFromConfigurationWithVariablesOrFromPath()
        {
            FakeEnvironment environment = new();
            environment.Variables["LOCALAPPDATA"] = "X:/Profile/AppData/Local";
            environment.Variables["PATH"] = "C:/a;C:/bin";
            FakeFileSystem files = new();
            files.Files.Add("X:/Profile/AppData/Local/ffmpeg.exe");
            files.Files.Add(Path.Combine("C:/bin", "ffprobe.exe"));
            StudioDoctor doctor = new(Settings(), new FakeToolRunner(), files, environment, new FakeSecrets(), _ => Task.FromResult(Status()), isWindows: true);

            Assert.Equal(Path.GetFullPath("X:/Profile/AppData/Local/ffmpeg.exe"), doctor.ResolveTool("%LOCALAPPDATA%/ffmpeg.exe", "ffmpeg"));
            Assert.Equal(Path.Combine("C:/bin", "ffprobe.exe"), doctor.ResolveTool(string.Empty, "ffprobe"));
            Assert.Null(doctor.ResolveTool(string.Empty, "x264"));
        }

        [Fact]
        public async Task BareCommandNamesAreLookedUpOnPath()
        {
            FakeEnvironment environment = new();
            environment.Variables["PATH"] = "C:/bin";
            FakeFileSystem files = new();
            files.Files.Add(Path.Combine("C:/bin", "ffmpeg.exe"));
            StudioSettings settings = Settings() with { Tools = new ToolOptions { Ffmpeg = "ffmpeg", Ffprobe = "ffprobe", TsMuxer = "tsMuxeR" } };
            StudioDoctor doctor = new(settings, new FakeToolRunner(), files, environment, new FakeSecrets(), _ => Task.FromResult(Status()), isWindows: true);

            Assert.Equal(Path.Combine("C:/bin", "ffmpeg.exe"), doctor.ResolveTool("ffmpeg", "ffmpeg"));
            DoctorReport report = await doctor.RunAsync(CancellationToken.None);
            Assert.Contains(report.Checks, c => c.Name == "tool ffmpeg" && c.Status == DoctorStatus.Ok);
            Assert.Contains(report.Checks, c => c.Name == "tool tsMuxeR" && c.Status == DoctorStatus.Failed && c.Detail.StartsWith("'tsMuxeR' not on PATH", StringComparison.Ordinal));
        }

        [Fact]
        public async Task OnLinuxTheLinuxToolsAreCheckedNativelyWithoutWsl()
        {
            FakeEnvironment environment = new();
            environment.Variables["PATH"] = "/usr/bin";
            FakeToolRunner tools = new() { Handler = (_, _) => new ToolRunResult(0, "tool version 1.0\n", string.Empty) };
            FakeFileSystem files = new();
            files.Files.UnionWith([Path.Combine("/usr/bin", "ffmpeg"), Path.Combine("/usr/bin", "x264"), Path.Combine("/opt/libbluray/bin", "index_dump")]);
            StudioSettings settings = Settings() with
            {
                Tools = new ToolOptions
                {
                    Ffmpeg = "ffmpeg", WslCommands = ["x264", "xorriso"], WslLibblurayBin = "/opt/libbluray/bin", WslLibblurayTools = ["index_dump", "mpls_dump"],
                },
            };
            StudioDoctor doctor = new(settings, tools, files, environment, new FakeSecrets(), _ => Task.FromResult(Status()), isWindows: false);

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            Assert.Contains(report.Checks, c => c.Name == "tool ffmpeg" && c.Status == DoctorStatus.Ok);
            Assert.Contains(report.Checks, c => c.Name == "linux x264" && c.Status == DoctorStatus.Ok);
            Assert.Contains(report.Checks, c => c.Name == "linux xorriso" && c.Status == DoctorStatus.Failed);
            Assert.Contains(report.Checks, c => c.Name == "libbluray tools" && c.Status == DoctorStatus.Failed && c.Detail.Contains("mpls_dump", StringComparison.Ordinal));
            Assert.DoesNotContain(tools.Calls, call => call.File == "wsl.exe");
        }

        [Fact]
        public async Task LoadedConfigurationOverridesAreReported()
        {
            StudioSettings settings = Settings() with { OverrideDirectory = "U:/config", OverrideFiles = ["U:/config/appsettings.json"] };
            (StudioDoctor doctor, _, _) = Create(settings: settings);

            DoctorReport report = await doctor.RunAsync(CancellationToken.None);

            DoctorCheck check = Assert.Single(report.Checks, c => c.Name == "configuration overrides");
            Assert.Equal(DoctorStatus.Ok, check.Status);
            Assert.Equal("loaded U:/config/appsettings.json", check.Detail);

            (StudioDoctor plain, _, _) = Create(settings: Settings() with { OverrideDirectory = "U:/config" });
            DoctorReport none = await plain.RunAsync(CancellationToken.None);
            Assert.Contains(none.Checks, c => c.Name == "configuration overrides" && c.Detail == "none (looked in U:/config)");
        }

        private static (StudioDoctor Doctor, FakeToolRunner Tools, FakeFileSystem Files) Create(
            StudioSettings? settings = null,
            FakeSecrets? secrets = null,
            Func<CancellationToken, Task<StudioSchemaStatus>>? status = null)
        {
            FakeToolRunner tools = new()
            {
                Handler = (file, arguments) => arguments.Contains("which")
                    ? new ToolRunResult(0, "/usr/bin/x264\n/usr/bin/xorriso\n", string.Empty)
                    : arguments.Contains("ls") ? new ToolRunResult(0, "index_dump\nmpls_dump\nREADME\n", string.Empty)
                    : new ToolRunResult(0, "tool version 1.0\nmore\n", string.Empty),
            };
            FakeFileSystem files = new();
            files.Files.UnionWith([Ffmpeg, Ffprobe, TsMuxer]);
            files.Directories.UnionWith(["S:/", "P:/"]);
            if (secrets is null)
            {
                secrets = new FakeSecrets();
                secrets.Secrets["bdmaker-dev-db"] = "fake";
            }

            StudioDoctor doctor = new(settings ?? Settings(), tools, files, new FakeEnvironment(), secrets, status ?? (_ => Task.FromResult(Status())), isWindows: true);
            return (doctor, tools, files);
        }

        private static StudioSettings Settings() => new()
        {
            EnvironmentName = "Development",
            Database = new StudioDatabaseOptions
            {
                Host = "db.example.test", Database = "bdmaker_dev", Username = "bdmaker_dev", CredentialTarget = "bdmaker-dev-db",
            },
            Workspace = new WorkspaceOptions { MediaRoot = "W:/bdmaker/media", OperationalRoot = "W:/bdmaker/work" },
            MediaRoots = new MediaRootsOptions { ReadOnly = ["S:/", "P:/", "T:/Archive"] },
            Tools = new ToolOptions
            {
                Ffmpeg = Ffmpeg, Ffprobe = Ffprobe, TsMuxer = TsMuxer,
                WslCommands = ["x264", "xorriso"], WslLibblurayTools = ["index_dump", "mpls_dump"],
            },
        };

        private static StudioSchemaStatus Status() => new()
        {
            Target = "postgresql://bdmaker_dev@db.example.test:5432/bdmaker_dev (schema studio)",
            ServerVersion = "PostgreSQL 18.7 on x86_64",
            CurrentUser = "bdmaker_dev",
            IsTls = true,
            SchemaName = "studio",
            SchemaExists = true,
            AppliedPartials = ["001_guard_target_schema.sql"],
            PendingPartials = [],
            EditedPartials = [],
            Tables = ["project"],
            ProjectCount = 1,
        };
    }
}
