using System.Data.Common;
using BluRayMakerPro9000.Data.Postgres.Connection;
using Dapper;
using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.PostgreSql;

namespace BluRayMakerPro9000.Data.Postgres.Deployment
{
    /// <summary>
    /// Reads a studio schema's state without changing anything (safe against any database).
    /// </summary>
    public sealed class StudioSchemaStatusReader
    {
        /// <summary>Reads the status of the schema on <paramref name="connectionString"/>'s search path.</summary>
        /// <param name="connectionString">A studio connection string.</param>
        /// <param name="partialsDirectory">The shipped partials to compare with.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        public async Task<StudioSchemaStatus> ReadAsync(string connectionString, string partialsDirectory, CancellationToken cancellationToken)
        {
            string schema = StudioIdentifiers.RequireSafe(StudioConnectionStrings.SchemaOf(connectionString), "The schema name");
            DbConnectionFactory plain = new(PostgreSqlDbProvider.Instance, StudioConnectionStrings.WithoutSearchPath(connectionString));
            await using DbConnection connection = plain.CreateConnection();
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            (string version, string user, bool tls) = await connection.QuerySingleAsync<(string, string, bool)>(new CommandDefinition(
                "SELECT version(), current_user::text, coalesce((SELECT ssl FROM pg_stat_ssl WHERE pid = pg_backend_pid()), false)",
                cancellationToken: cancellationToken)).ConfigureAwait(false);
            List<string> tables = [.. await connection.QueryAsync<string>(new CommandDefinition(
                "SELECT table_name::text FROM information_schema.tables WHERE table_schema = @Schema AND table_type = 'BASE TABLE' ORDER BY table_name",
                new { Schema = schema },
                cancellationToken: cancellationToken)).ConfigureAwait(false)];
            bool exists = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
                "SELECT EXISTS (SELECT 1 FROM pg_namespace WHERE nspname = @Schema)",
                new { Schema = schema },
                cancellationToken: cancellationToken)).ConfigureAwait(false);

            IReadOnlyList<string> shipped = StudioPartials.ListNames(partialsDirectory);
            HashSet<string> applied = new(StringComparer.OrdinalIgnoreCase);
            if (tables.Contains("database_partial_history"))
            {
                // The schema name was checked as a safe identifier; it qualifies the history table explicitly.
                applied.UnionWith(await connection.QueryAsync<string>(new CommandDefinition(
                    $"SELECT partial_name FROM {schema}.database_partial_history WHERE folder_name = @Folder",
                    new { Folder = StudioPartials.MigrationTargetName },
                    cancellationToken: cancellationToken)).ConfigureAwait(false));
            }

            IReadOnlyList<string> edited = [];
            if (tables.Contains(StudioPartials.HashTableName))
            {
                edited = await StudioSchemaDeployer.FindEditedAsync(
                    new DbConnectionFactory(PostgreSqlDbProvider.Instance, connectionString),
                    applied,
                    StudioPartials.ListHashes(partialsDirectory),
                    cancellationToken).ConfigureAwait(false);
            }

            long? projects = tables.Contains("project")
                ? await connection.ExecuteScalarAsync<long>(new CommandDefinition($"SELECT count(*) FROM {schema}.project", cancellationToken: cancellationToken)).ConfigureAwait(false)
                : null;

            return new StudioSchemaStatus
            {
                Target = StudioConnectionStrings.Describe(connectionString),
                ServerVersion = version,
                CurrentUser = user,
                IsTls = tls,
                SchemaName = schema,
                SchemaExists = exists,
                AppliedPartials = [.. applied.Order(StringComparer.OrdinalIgnoreCase)],
                PendingPartials = [.. shipped.Where(name => !applied.Contains(name))],
                EditedPartials = edited,
                Tables = tables,
                ProjectCount = projects,
            };
        }
    }
}
