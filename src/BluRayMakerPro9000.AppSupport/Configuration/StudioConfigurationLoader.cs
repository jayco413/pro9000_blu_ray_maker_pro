using BluRayMakerPro9000.AppSupport.Environment;
using Microsoft.Extensions.Configuration;

namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// Loads <see cref="StudioSettings"/> in layers, later layers winning:
    /// <list type="number">
    /// <item><c>appsettings.json</c> and <c>appsettings.&lt;Environment&gt;.json</c> beside the executable (both required);</item>
    /// <item>the optional override folder: the folder named by <c>BDMAKER_CONFIG_DIR</c> if set (it must exist),
    /// otherwise the per-user configuration folder (<see cref="StudioUserDirectories.ConfigurationDirectory"/>); in it
    /// <c>appsettings.json</c> and <c>appsettings.&lt;Environment&gt;.json</c>, both optional;</item>
    /// <item>environment variables prefixed <c>BDMAKER_</c> (for example <c>BDMAKER_StudioDatabase__Schema</c>).</item>
    /// </list>
    /// Empty workspaces then default to folders below the per-user data folder.
    /// </summary>
    public static class StudioConfigurationLoader
    {
        /// <summary>The prefix of environment-variable overrides.</summary>
        public const string EnvironmentPrefix = "BDMAKER_";

        /// <summary>The variable naming the override folder (instead of the per-user configuration folder).</summary>
        public const string ConfigDirectoryVariable = "BDMAKER_CONFIG_DIR";

        /// <summary>The default media workspace folder name below the per-user data folder.</summary>
        public const string DefaultMediaFolderName = "media";

        /// <summary>The default operational workspace folder name below the per-user data folder.</summary>
        public const string DefaultOperationalFolderName = "work";

        /// <summary>Loads the settings of the environment selected by <c>DOTNET_ENVIRONMENT</c>.</summary>
        /// <param name="baseDirectory">The folder holding the appsettings files (the executable's folder).</param>
        /// <param name="environment">The process environment.</param>
        /// <exception cref="StudioConfigurationException">The environment is not selected or a file or folder is missing.</exception>
        public static StudioSettings Load(string baseDirectory, IEnvironmentReader environment)
        {
            return Load(baseDirectory, environment, OperatingSystem.IsWindows());
        }

        /// <summary>Loads the settings, with the per-user folder conventions of the given platform.</summary>
        /// <param name="baseDirectory">The folder holding the appsettings files (the executable's folder).</param>
        /// <param name="environment">The process environment.</param>
        /// <param name="isWindows">Whether Windows per-user folders apply (otherwise XDG).</param>
        /// <exception cref="StudioConfigurationException">The environment is not selected or a file or folder is missing.</exception>
        public static StudioSettings Load(string baseDirectory, IEnvironmentReader environment, bool isWindows)
        {
            ArgumentNullException.ThrowIfNull(environment);
            string environmentName = StudioEnvironment.Resolve(environment);
            string[] fileNames = ["appsettings.json", $"appsettings.{environmentName}.json"];
            foreach (string file in fileNames)
            {
                if (!File.Exists(Path.Combine(baseDirectory, file)))
                {
                    throw new StudioConfigurationException($"Configuration file '{file}' is missing from {baseDirectory}.");
                }
            }

            string? overrideDirectory = FindOverrideDirectory(environment, isWindows);
            List<string> overrideFiles = overrideDirectory is null
                ? []
                : [.. fileNames.Select(file => Path.GetFullPath(Path.Combine(overrideDirectory, file))).Where(File.Exists)];

            IConfigurationBuilder builder = new ConfigurationBuilder()
                .SetBasePath(baseDirectory)
                .AddJsonFile(fileNames[0], optional: false, reloadOnChange: false)
                .AddJsonFile(fileNames[1], optional: false, reloadOnChange: false);
            foreach (string file in overrideFiles)
            {
                builder.AddJsonFile(file, optional: false, reloadOnChange: false);
            }

            IConfigurationRoot configuration = builder.AddEnvironmentVariables(EnvironmentPrefix).Build();
            StudioSettings settings = Bind(configuration, environmentName) with
            {
                OverrideDirectory = overrideDirectory,
                OverrideFiles = overrideFiles,
            };
            ApplyWorkspaceDefaults(settings.Workspace, StudioUserDirectories.DataDirectory(environment, isWindows));
            return settings;
        }

        /// <summary>Binds settings from an already-built configuration (used by tests and hosts).</summary>
        public static StudioSettings Bind(IConfiguration configuration, string environmentName)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            return new StudioSettings
            {
                EnvironmentName = environmentName,
                Database = configuration.GetSection(StudioDatabaseOptions.SectionName).Get<StudioDatabaseOptions>() ?? new StudioDatabaseOptions(),
                Workspace = configuration.GetSection(WorkspaceOptions.SectionName).Get<WorkspaceOptions>() ?? new WorkspaceOptions(),
                MediaRoots = configuration.GetSection(MediaRootsOptions.SectionName).Get<MediaRootsOptions>() ?? new MediaRootsOptions(),
                Tools = configuration.GetSection(ToolOptions.SectionName).Get<ToolOptions>() ?? new ToolOptions(),
            };
        }

        /// <summary>
        /// Returns the override folder: <c>BDMAKER_CONFIG_DIR</c> when set (it must exist), otherwise the per-user
        /// configuration folder (which need not exist), or <c>null</c> when neither is known.
        /// </summary>
        /// <exception cref="StudioConfigurationException"><c>BDMAKER_CONFIG_DIR</c> names a folder that does not exist.</exception>
        public static string? FindOverrideDirectory(IEnvironmentReader environment, bool isWindows)
        {
            ArgumentNullException.ThrowIfNull(environment);
            string? configured = environment.GetVariable(ConfigDirectoryVariable);
            if (!string.IsNullOrWhiteSpace(configured))
            {
                string directory = Path.GetFullPath(configured.Trim());
                return Directory.Exists(directory)
                    ? directory
                    : throw new StudioConfigurationException(
                        $"{ConfigDirectoryVariable} is set to '{configured}', but that folder does not exist. Create it or unset the variable.");
            }

            return StudioUserDirectories.ConfigurationDirectory(environment, isWindows);
        }

        /// <summary>Fills empty workspaces with folders below <paramref name="dataDirectory"/> (when it is known).</summary>
        public static void ApplyWorkspaceDefaults(WorkspaceOptions workspace, string? dataDirectory)
        {
            ArgumentNullException.ThrowIfNull(workspace);
            if (dataDirectory is null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(workspace.MediaRoot))
            {
                workspace.MediaRoot = Path.Combine(dataDirectory, DefaultMediaFolderName);
            }

            if (string.IsNullOrWhiteSpace(workspace.OperationalRoot))
            {
                workspace.OperationalRoot = Path.Combine(dataDirectory, DefaultOperationalFolderName);
            }
        }
    }
}
