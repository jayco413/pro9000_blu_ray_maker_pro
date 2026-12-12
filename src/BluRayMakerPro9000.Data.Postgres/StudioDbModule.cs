using BluRayMakerPro9000.Data.Postgres.Connection;
using BluRayMakerPro9000.Data.Postgres.Export;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using JayCo413.DataManager.GeneralDatabase;
using Microsoft.Extensions.DependencyInjection;

namespace BluRayMakerPro9000.Data.Postgres
{
    /// <summary>
    /// The studio database module (DATABASE_GUIDELINES.md section 1.1): registers the connection factory, the
    /// repositories, the snapshot reader and the importer for one PostgreSQL connection string.
    /// </summary>
    public sealed class StudioDbModule : IDbModule
    {
        /// <inheritdoc />
        public void Register(IServiceCollection services, DbProvider provider, string connectionString)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(provider);
            if (!provider.Is(JayCo413.DataManager.PostgreSql.PostgreSqlDbProvider.ProviderName))
            {
                throw new NotSupportedException($"The studio database supports PostgreSQL only, not '{provider.Name}'.");
            }

            StudioDatabaseConnectionFactory factory = new(connectionString);
            services.AddSingleton(factory);
            services.AddSingleton<DbConnectionFactory>(factory);
            services.AddSingleton<ProjectRepository>();
            services.AddSingleton<AssetRepository>();
            services.AddSingleton<EncodeProfileRepository>();
            services.AddSingleton<TitleRepository>();
            services.AddSingleton<ChapterRepository>();
            services.AddSingleton<AudioTrackRepository>();
            services.AddSingleton<SubtitleTrackRepository>();
            services.AddSingleton<MenuRepository>();
            services.AddSingleton<BuildRepository>();
            services.AddSingleton<ProjectSnapshotReader>();
            services.AddSingleton<ProjectImporter>();
        }
    }
}
