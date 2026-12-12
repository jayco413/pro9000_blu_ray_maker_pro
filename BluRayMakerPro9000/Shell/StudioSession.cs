using BluRayMakerPro9000.AppSupport;
using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Credentials;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.AppSupport.Environment;
using BluRayMakerPro9000.AppSupport.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BluRayMakerPro9000.Shell
{
    /// <summary>
    /// The studio as the GUI sees it: settings, identity, and the database services, created on first use. Settings that
    /// fail to load (no <c>DOTNET_ENVIRONMENT</c>, a broken appsettings file) do not stop the GUI: windows that need the
    /// database show <see cref="LoadError"/> instead, and the plan windows still work.
    /// </summary>
    internal sealed class StudioSession : IDisposable
    {
        /// <summary>The PostgreSQL application name of the GUI.</summary>
        public const string ApplicationName = "bdmaker-gui";

        private readonly ISecretSource _secrets;
        private readonly IEnvironmentReader _environment;
        private ServiceProvider? _services;

        private StudioSession(StudioSettings? settings, string? loadError, ISecretSource secrets, IEnvironmentReader environment, IStudioFileSystem files, IToolRunner tools)
        {
            Settings = settings;
            LoadError = loadError;
            _secrets = secrets;
            _environment = environment;
            Files = files;
            Tools = tools;
            Runtime = settings is null ? null : new StudioRuntime(settings, secrets, environment, ApplicationName, "gui");
        }

        /// <summary>Gets the settings, or null when they failed to load.</summary>
        public StudioSettings? Settings { get; }

        /// <summary>Gets why the settings failed to load, or null.</summary>
        public string? LoadError { get; }

        /// <summary>Gets the runtime, or null when the settings failed to load.</summary>
        public StudioRuntime? Runtime { get; }

        /// <summary>Gets the file system.</summary>
        public IStudioFileSystem Files { get; }

        /// <summary>Gets the tool runner.</summary>
        public IToolRunner Tools { get; }

        /// <summary>Gets the environment name for the status bar.</summary>
        public string EnvironmentName => Settings?.EnvironmentName ?? "not configured";

        /// <summary>Gets who changes are recorded as.</summary>
        public string ActorName => Runtime?.Actor.Value ?? Environment.UserName;

        /// <summary>Gets a description of the database (no secrets).</summary>
        public string DatabaseDescription => Runtime?.DatabaseDescription ?? "no database";

        /// <summary>Gets the project service.</summary>
        public StudioProjectService Projects => Service<StudioProjectService>();

        /// <summary>Gets the menu service.</summary>
        public StudioMenuService Menus => Service<StudioMenuService>();

        /// <summary>Creates the session of the real process.</summary>
        public static StudioSession ForProcess()
        {
            SystemEnvironmentReader environment = new();
            return Create(environment, PlatformSecretSource.Create(), new SystemStudioFileSystem(), new SystemToolRunner(),
                () => StudioConfigurationLoader.Load(AppContext.BaseDirectory, environment));
        }

        /// <summary>Creates a session from parts (tests pass fakes and a loader that throws).</summary>
        public static StudioSession Create(IEnvironmentReader environment, ISecretSource secrets, IStudioFileSystem files, IToolRunner tools, Func<StudioSettings> loadSettings)
        {
            try
            {
                return new StudioSession(loadSettings(), null, secrets, environment, files, tools);
            }
            catch (Exception ex) when (ex is StudioConfigurationException or InvalidOperationException or IOException)
            {
                return new StudioSession(null, ex.Message, secrets, environment, files, tools);
            }
        }

        /// <summary>Creates the doctor, or null when the settings failed to load.</summary>
        public StudioDoctor? CreateDoctor() => Runtime?.CreateDoctor(Tools, Files);

        /// <inheritdoc />
        public void Dispose() => _services?.Dispose();

        private T Service<T>()
            where T : notnull
        {
            if (Runtime is null)
            {
                throw new StudioUnavailableException(LoadError ?? "The studio settings are not loaded.");
            }

            _services ??= Runtime.CreateDatabaseServices(Files);
            return _services.GetRequiredService<T>();
        }
    }

    /// <summary>Thrown when a window needs the database but the settings failed to load.</summary>
    /// <param name="message">Why.</param>
    internal sealed class StudioUnavailableException(string message) : Exception(message);
}
