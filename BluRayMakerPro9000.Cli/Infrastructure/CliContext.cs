using BluRayMakerPro9000.AppSupport;
using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Credentials;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.AppSupport.Environment;

namespace BluRayMakerPro9000.Cli.Infrastructure
{
    /// <summary>
    /// What the verbs need from the outside world, injected so tests can run verbs without a console, a credential or
    /// a database.
    /// </summary>
    public sealed class CliContext
    {
        /// <summary>The PostgreSQL application name of the command line.</summary>
        public const string ApplicationName = "bdmaker";

        /// <summary>Gets or sets standard output.</summary>
        public required TextWriter Out { get; init; }

        /// <summary>Gets or sets standard error.</summary>
        public required TextWriter Error { get; init; }

        /// <summary>Gets the process environment.</summary>
        public required IEnvironmentReader Environment { get; init; }

        /// <summary>Gets the credential store.</summary>
        public required ISecretSource Secrets { get; init; }

        /// <summary>Gets the file system.</summary>
        public required IStudioFileSystem Files { get; init; }

        /// <summary>Gets the tool runner.</summary>
        public required IToolRunner Tools { get; init; }

        /// <summary>Gets the settings loader (reads <c>DOTNET_ENVIRONMENT</c> and the appsettings files).</summary>
        public required Func<StudioSettings> LoadSettings { get; init; }

        /// <summary>Creates the runtime over freshly loaded settings.</summary>
        public StudioRuntime CreateRuntime(StudioSettings settings)
        {
            return new StudioRuntime(settings, Secrets, Environment, ApplicationName, "cli");
        }

        /// <summary>Creates the context of a real process.</summary>
        public static CliContext ForProcess()
        {
            SystemEnvironmentReader environment = new();
            return new CliContext
            {
                Out = Console.Out,
                Error = Console.Error,
                Environment = environment,
                Secrets = PlatformSecretSource.Create(),
                Files = new SystemStudioFileSystem(),
                Tools = new SystemToolRunner(),
                LoadSettings = () => StudioConfigurationLoader.Load(AppContext.BaseDirectory, environment),
            };
        }
    }
}
