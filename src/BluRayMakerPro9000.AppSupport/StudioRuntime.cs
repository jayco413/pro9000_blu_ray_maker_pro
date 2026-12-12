using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Credentials;
using BluRayMakerPro9000.AppSupport.Database;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.AppSupport.Environment;
using BluRayMakerPro9000.AppSupport.Identity;
using BluRayMakerPro9000.AppSupport.Safety;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Data.Postgres;
using BluRayMakerPro9000.Data.Postgres.Deployment;
using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.PostgreSql;
using Microsoft.Extensions.DependencyInjection;

namespace BluRayMakerPro9000.AppSupport
{
    /// <summary>
    /// The composition root both executables share: settings, actor, credential access, the database services and the
    /// doctor. Nothing touches the database or the credential store until a database service is asked for.
    /// </summary>
    public sealed class StudioRuntime
    {
        private readonly ISecretSource _secrets;
        private readonly IEnvironmentReader _environment;
        private readonly string _applicationName;

        /// <summary>Creates the runtime.</summary>
        /// <param name="settings">The loaded settings.</param>
        /// <param name="secrets">The credential store.</param>
        /// <param name="environment">The process environment.</param>
        /// <param name="applicationName">The PostgreSQL application name (<c>bdmaker</c> or <c>BluRayMakerPro9000</c>).</param>
        /// <param name="channel">The actor channel (<c>cli</c> or <c>gui</c>).</param>
        public StudioRuntime(StudioSettings settings, ISecretSource secrets, IEnvironmentReader environment, string applicationName, string channel)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _environment = environment ?? throw new ArgumentNullException(nameof(environment));
            _applicationName = applicationName;
            Actor = ActorIdentity.Resolve(environment, channel);
        }

        /// <summary>Gets the settings.</summary>
        public StudioSettings Settings { get; }

        /// <summary>Gets the actor recorded on every change.</summary>
        public ActorIdentity Actor { get; }

        /// <summary>Gets where the database is, without credentials.</summary>
        public string DatabaseDescription => StudioConnectionStringBuilder.Describe(Settings.Database);

        /// <summary>Gets the guard over the read-only media roots.</summary>
        public ReadOnlyRootGuard ReadOnlyGuard => new(Settings.MediaRoots.ReadOnly);

        /// <summary>Builds the connection string (reads the credential). Never log the result.</summary>
        public string BuildConnectionString()
        {
            return StudioConnectionStringBuilder.Build(Settings.Database, _secrets, Actor, _applicationName);
        }

        /// <summary>Builds the database services (repositories, project and menu services) on a fresh connection string.</summary>
        public ServiceProvider CreateDatabaseServices(IStudioFileSystem files)
        {
            DbProvider provider = new DbProviderRegistry([PostgreSqlDbProvider.Instance])
                .GetRequiredProvider(Settings.Database.Provider, StudioDatabaseOptions.SectionName);
            ServiceCollection services = new();
            services.AddDbModule<StudioDbModule>(provider, BuildConnectionString());
            services.AddSingleton(files);
            services.AddSingleton(ReadOnlyGuard);
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<StudioProjectService>();
            services.AddSingleton<StudioMenuService>();
            return services.BuildServiceProvider();
        }

        /// <summary>Reads the schema status of the configured database (read-only).</summary>
        public Task<StudioSchemaStatus> ReadSchemaStatusAsync(CancellationToken cancellationToken)
        {
            return new StudioSchemaStatusReader().ReadAsync(BuildConnectionString(), StudioPartials.DefaultDirectory, cancellationToken);
        }

        /// <summary>Creates the doctor.</summary>
        public StudioDoctor CreateDoctor(IToolRunner tools, IStudioFileSystem files)
        {
            return new StudioDoctor(Settings, tools, files, _environment, _secrets, ReadSchemaStatusAsync);
        }
    }
}
