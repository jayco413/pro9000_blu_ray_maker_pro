using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Credentials;
using BluRayMakerPro9000.AppSupport.Database;
using BluRayMakerPro9000.AppSupport.Environment;
using BluRayMakerPro9000.AppSupport.Safety;
using BluRayMakerPro9000.Data.Postgres.Deployment;

namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// Checks that this machine can run the studio: configuration overrides, tools (native, and on Windows the WSL
    /// distribution), the credential and database, read-only source roots and writable workspaces. Read-only apart from
    /// creating and deleting a probe file in each workspace.
    /// </summary>
    public sealed class StudioDoctor
    {
        private static readonly TimeSpan ToolTimeout = TimeSpan.FromSeconds(30);

        private readonly StudioSettings _settings;
        private readonly IToolRunner _tools;
        private readonly IStudioFileSystem _files;
        private readonly IEnvironmentReader _environment;
        private readonly ISecretSource _secrets;
        private readonly Func<CancellationToken, Task<StudioSchemaStatus>> _readDatabaseStatus;
        private readonly bool _isWindows;

        /// <summary>Creates the doctor.</summary>
        /// <param name="settings">The loaded settings.</param>
        /// <param name="tools">Runs tools to read their versions.</param>
        /// <param name="files">The file system.</param>
        /// <param name="environment">The process environment (PATH, variables).</param>
        /// <param name="secrets">The credential store (only presence is checked).</param>
        /// <param name="readDatabaseStatus">Connects and reads the schema status.</param>
        /// <param name="isWindows">
        /// Whether Windows conventions apply (<c>.exe</c> names, Linux tools through WSL); <c>null</c> means the current OS.
        /// Elsewhere the Linux tools are looked up natively (PATH and <see cref="ToolOptions.WslLibblurayBin"/>).
        /// </param>
        public StudioDoctor(
            StudioSettings settings,
            IToolRunner tools,
            IStudioFileSystem files,
            IEnvironmentReader environment,
            ISecretSource secrets,
            Func<CancellationToken, Task<StudioSchemaStatus>> readDatabaseStatus,
            bool? isWindows = null)
        {
            _isWindows = isWindows ?? OperatingSystem.IsWindows();
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _tools = tools ?? throw new ArgumentNullException(nameof(tools));
            _files = files ?? throw new ArgumentNullException(nameof(files));
            _environment = environment ?? throw new ArgumentNullException(nameof(environment));
            _secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _readDatabaseStatus = readDatabaseStatus ?? throw new ArgumentNullException(nameof(readDatabaseStatus));
        }

        /// <summary>Runs every check.</summary>
        public async Task<DoctorReport> RunAsync(CancellationToken cancellationToken)
        {
            List<DoctorCheck> checks =
            [
                new("environment", DoctorCategory.Environment, DoctorStatus.Ok, _settings.EnvironmentName),
                CheckConfigurationOverrides(),
            ];
            ToolOptions tools = _settings.Tools;
            checks.Add(await CheckWindowsToolAsync("ffmpeg", tools.Ffmpeg, ["-hide_banner", "-version"], required: true, cancellationToken).ConfigureAwait(false));
            checks.Add(await CheckWindowsToolAsync("ffprobe", tools.Ffprobe, ["-hide_banner", "-version"], required: true, cancellationToken).ConfigureAwait(false));
            checks.Add(await CheckWindowsToolAsync("tsMuxeR", tools.TsMuxer, [], required: true, cancellationToken).ConfigureAwait(false));
            checks.Add(await CheckWindowsToolAsync("x264", tools.X264, ["--version"], required: false, cancellationToken).ConfigureAwait(false));
            checks.AddRange(_isWindows ? await CheckWslAsync(cancellationToken).ConfigureAwait(false) : CheckLinuxTools());
            checks.AddRange(await CheckDatabaseAsync(cancellationToken).ConfigureAwait(false));
            checks.AddRange(CheckReadOnlyRoots());
            checks.AddRange(await CheckWorkspacesAsync(cancellationToken).ConfigureAwait(false));
            return new DoctorReport(checks);
        }

        /// <summary>
        /// Resolves a tool: the configured path (with <c>%VARIABLE%</c> expansion) when it is a path; a bare command
        /// name (no folder) or an empty setting is looked up on PATH (the empty setting under <paramref name="name"/>).
        /// </summary>
        internal string? ResolveTool(string configured, string name)
        {
            string command = name;
            if (!string.IsNullOrWhiteSpace(configured))
            {
                string path = _environment.ExpandVariables(configured.Trim());
                if (IsPath(path))
                {
                    return _files.FileExists(path) ? Path.GetFullPath(path) : null;
                }

                command = path;
            }

            string[] names = _isWindows && !command.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? [command + ".exe", command] : [command];
            foreach (string directory in (_environment.GetVariable("PATH") ?? string.Empty).Split(_isWindows ? ';' : ':', StringSplitOptions.RemoveEmptyEntries))
            {
                foreach (string candidate in names)
                {
                    string path = Path.Combine(directory.Trim().Trim('"'), candidate);
                    if (_files.FileExists(path))
                    {
                        return path;
                    }
                }
            }

            return null;
        }

        private async Task<DoctorCheck> CheckWindowsToolAsync(string name, string configured, IReadOnlyList<string> versionArguments, bool required, CancellationToken cancellationToken)
        {
            string checkName = $"tool {name}";
            string? path = ResolveTool(configured, name);
            if (path is null)
            {
                string where = string.IsNullOrWhiteSpace(configured) || !IsPath(configured.Trim())
                    ? $"'{(string.IsNullOrWhiteSpace(configured) ? name : configured.Trim())}' not on PATH"
                    : $"configured path '{configured}' not found";
                return new DoctorCheck(
                    checkName,
                    DoctorCategory.Tool,
                    required ? DoctorStatus.Failed : DoctorStatus.Warning,
                    $"{where} (Tools:{name}){(required ? string.Empty : "; optional, the Linux x264 is used")}");
            }

            ToolRunResult result = await _tools.RunAsync(path, versionArguments, ToolTimeout, cancellationToken).ConfigureAwait(false);
            string version = FirstLine(result.StandardOutput) ?? FirstLine(result.StandardError) ?? "no version output";
            return result.CouldNotRun
                ? new DoctorCheck(checkName, DoctorCategory.Tool, required ? DoctorStatus.Failed : DoctorStatus.Warning, $"{path}: {result.StandardError}")
                : new DoctorCheck(checkName, DoctorCategory.Tool, DoctorStatus.Ok, $"{version} ({path})");
        }

        private DoctorCheck CheckConfigurationOverrides()
        {
            string detail = _settings.OverrideFiles.Count > 0
                ? $"loaded {string.Join(", ", _settings.OverrideFiles)}"
                : _settings.OverrideDirectory is null
                    ? "none (no per-user configuration folder)"
                    : $"none (looked in {_settings.OverrideDirectory})";
            return new DoctorCheck("configuration overrides", DoctorCategory.Environment, DoctorStatus.Ok, detail);
        }

        private List<DoctorCheck> CheckLinuxTools()
        {
            ToolOptions tools = _settings.Tools;
            List<DoctorCheck> checks = [];
            foreach (string command in tools.WslCommands)
            {
                checks.Add(ResolveTool(string.Empty, command) is string path
                    ? new DoctorCheck($"linux {command}", DoctorCategory.Tool, DoctorStatus.Ok, path)
                    : new DoctorCheck($"linux {command}", DoctorCategory.Tool, DoctorStatus.Failed, "not on PATH"));
            }

            if (tools.WslLibblurayTools.Count > 0)
            {
                List<string> missing = [.. tools.WslLibblurayTools.Where(tool => !_files.FileExists(Path.Combine(tools.WslLibblurayBin, tool)))];
                checks.Add(missing.Count == 0
                    ? new DoctorCheck("libbluray tools", DoctorCategory.Tool, DoctorStatus.Ok, $"{tools.WslLibblurayTools.Count} tools in {tools.WslLibblurayBin}")
                    : new DoctorCheck(
                        "libbluray tools",
                        DoctorCategory.Tool,
                        DoctorStatus.Failed,
                        $"missing in {tools.WslLibblurayBin}: {string.Join(", ", missing)} (build with scripts/disc/build-libbluray-tools.sh)"));
            }

            return checks;
        }

        private static bool IsPath(string value) => value.Contains('/', StringComparison.Ordinal) || value.Contains('\\', StringComparison.Ordinal);

        private async Task<List<DoctorCheck>> CheckWslAsync(CancellationToken cancellationToken)
        {
            ToolOptions tools = _settings.Tools;
            List<DoctorCheck> checks = [];
            string distribution = tools.WslDistribution;
            if (tools.WslCommands.Count > 0)
            {
                ToolRunResult which = await _tools.RunAsync("wsl.exe", ["-d", distribution, "--exec", "which", .. tools.WslCommands], ToolTimeout, cancellationToken)
                    .ConfigureAwait(false);
                if (which.CouldNotRun)
                {
                    checks.Add(new DoctorCheck($"wsl {distribution}", DoctorCategory.Tool, DoctorStatus.Failed, which.StandardError));
                    return checks;
                }

                HashSet<string> found = [.. Lines(which.StandardOutput).Select(line => line[(line.LastIndexOf('/') + 1)..])];
                foreach (string command in tools.WslCommands)
                {
                    checks.Add(found.Contains(command)
                        ? new DoctorCheck($"wsl {command}", DoctorCategory.Tool, DoctorStatus.Ok, Lines(which.StandardOutput).First(line => line.EndsWith("/" + command, StringComparison.Ordinal)))
                        : new DoctorCheck($"wsl {command}", DoctorCategory.Tool, DoctorStatus.Failed, $"not found in WSL distribution '{distribution}'"));
                }
            }

            if (tools.WslLibblurayTools.Count > 0)
            {
                ToolRunResult list = await _tools.RunAsync("wsl.exe", ["-d", distribution, "--exec", "ls", "-1", tools.WslLibblurayBin], ToolTimeout, cancellationToken)
                    .ConfigureAwait(false);
                HashSet<string> present = [.. Lines(list.StandardOutput)];
                List<string> missing = [.. tools.WslLibblurayTools.Where(tool => !present.Contains(tool))];
                checks.Add(missing.Count == 0
                    ? new DoctorCheck("wsl libbluray tools", DoctorCategory.Tool, DoctorStatus.Ok, $"{tools.WslLibblurayTools.Count} tools in {tools.WslLibblurayBin}")
                    : new DoctorCheck(
                        "wsl libbluray tools",
                        DoctorCategory.Tool,
                        DoctorStatus.Failed,
                        $"missing in {tools.WslLibblurayBin}: {string.Join(", ", missing)} (build with scripts/disc/build-libbluray-tools.sh)"));
            }

            return checks;
        }

        private async Task<List<DoctorCheck>> CheckDatabaseAsync(CancellationToken cancellationToken)
        {
            StudioDatabaseOptions database = _settings.Database;
            IReadOnlyList<string> problems = database.Validate();
            if (problems.Count > 0)
            {
                return [new DoctorCheck("database settings", DoctorCategory.Database, DoctorStatus.Failed, string.Join(" ", problems))];
            }

            List<DoctorCheck> checks = [];
            if (_secrets.ReadSecret(database.CredentialTarget) is null)
            {
                checks.Add(new DoctorCheck(
                    "database credential", DoctorCategory.Database, DoctorStatus.Failed, PlatformSecretSource.DescribeMissing(database.CredentialTarget, _isWindows)));
                return checks;
            }

            checks.Add(new DoctorCheck("database credential", DoctorCategory.Database, DoctorStatus.Ok, PlatformSecretSource.DescribePresent(database.CredentialTarget, _isWindows)));
            try
            {
                StudioSchemaStatus status = await _readDatabaseStatus(cancellationToken).ConfigureAwait(false);
                checks.Add(new DoctorCheck(
                    "database connection",
                    DoctorCategory.Database,
                    status.IsTls || !database.RequireTls ? DoctorStatus.Ok : DoctorStatus.Failed,
                    $"{StudioConnectionStringBuilder.Describe(database)} as {status.CurrentUser}, TLS {(status.IsTls ? "on" : "off")}, {FirstWords(status.ServerVersion, 2)}"));
                checks.Add(new DoctorCheck(
                    "database schema",
                    DoctorCategory.Database,
                    status.EditedPartials.Count > 0 ? DoctorStatus.Failed : status.IsCurrent ? DoctorStatus.Ok : DoctorStatus.Warning,
                    !status.SchemaExists ? $"schema '{status.SchemaName}' not deployed (bdmaker db deploy)"
                    : status.EditedPartials.Count > 0 ? $"edited partials: {string.Join(", ", status.EditedPartials)}"
                    : status.PendingPartials.Count > 0 ? $"pending partials: {string.Join(", ", status.PendingPartials)} (bdmaker db deploy)"
                    : $"current ({status.AppliedPartials.Count} partials, {status.ProjectCount} projects)"));
            }
            catch (Exception exception) when (exception is Npgsql.NpgsqlException or TimeoutException or InvalidOperationException or ArgumentException)
            {
                checks.Add(new DoctorCheck("database connection", DoctorCategory.Database, DoctorStatus.Failed, $"{StudioConnectionStringBuilder.Describe(database)}: {exception.Message}"));
            }

            return checks;
        }

        private IEnumerable<DoctorCheck> CheckReadOnlyRoots()
        {
            foreach (string root in _settings.MediaRoots.ReadOnly)
            {
                string name = $"read-only root {root}";
                if (!_files.DirectoryExists(root))
                {
                    yield return new DoctorCheck(name, DoctorCategory.Storage, DoctorStatus.Warning, "not present (drive offline or not mounted)");
                }
                else
                {
                    yield return _files.CanList(root)
                        ? new DoctorCheck(name, DoctorCategory.Storage, DoctorStatus.Ok, "readable")
                        : new DoctorCheck(name, DoctorCategory.Storage, DoctorStatus.Warning, "present but not readable");
                }
            }
        }

        private async Task<List<DoctorCheck>> CheckWorkspacesAsync(CancellationToken cancellationToken)
        {
            ReadOnlyRootGuard guard = new(_settings.MediaRoots.ReadOnly);
            List<DoctorCheck> checks = [];
            foreach ((string key, string path) in new[]
            {
                (nameof(WorkspaceOptions.MediaRoot), _settings.Workspace.MediaRoot),
                (nameof(WorkspaceOptions.OperationalRoot), _settings.Workspace.OperationalRoot),
            })
            {
                string name = $"workspace {key}";
                if (string.IsNullOrWhiteSpace(path))
                {
                    checks.Add(new DoctorCheck(name, DoctorCategory.Storage, DoctorStatus.Failed, $"{WorkspaceOptions.SectionName}:{key} is not configured"));
                    continue;
                }

                if (guard.FindRoot(path) is string root)
                {
                    checks.Add(new DoctorCheck(name, DoctorCategory.Storage, DoctorStatus.Failed, $"'{path}' is under the read-only root '{root}'; not probed"));
                    continue;
                }

                string? error = await _files.ProbeWritableAsync(path, cancellationToken).ConfigureAwait(false);
                checks.Add(error is null
                    ? new DoctorCheck(name, DoctorCategory.Storage, DoctorStatus.Ok, $"{path} writable")
                    : new DoctorCheck(name, DoctorCategory.Storage, DoctorStatus.Failed, $"{path}: {error}"));
            }

            return checks;
        }

        private static IEnumerable<string> Lines(string text) =>
            text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private static string? FirstLine(string text) => Lines(text).FirstOrDefault();

        private static string FirstWords(string text, int count) => string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(count));
    }
}
