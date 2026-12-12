using System.Data.Common;
using BluRayMakerPro9000.Data.Postgres.Connection;
using Dapper;
using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.Migration;
using JayCo413.DataManager.PostgreSql;

namespace BluRayMakerPro9000.Data.Postgres.Deployment
{
    /// <summary>
    /// Deploys the studio schema through DataManager's migration components (DATABASE_GUIDELINES.md section 2): each
    /// partial once, in order, recorded in the schema's own <c>database_partial_history</c>, plus a SHA-256 per applied
    /// partial so an edited partial is refused instead of silently diverging.
    /// </summary>
    /// <remarks>
    /// <b>Write-capable.</b> A deployment changes a database's schema. Callers decide whether the target may be written
    /// (the CLI refuses the production database without explicit confirmation).
    /// </remarks>
    public sealed class StudioSchemaDeployer
    {
        /// <summary>Deploys: creates the schema if asked and missing, refuses edited partials, applies pending partials.</summary>
        /// <exception cref="StudioSchemaException">An applied partial was edited.</exception>
        /// <exception cref="InvalidOperationException">A partial failed; the inner exception says why.</exception>
        public async Task<StudioSchemaDeploymentResult> DeployAsync(StudioSchemaDeployment deployment, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(deployment);
            StudioIdentifiers.RequireSafe(deployment.SchemaName, "The schema name");
            if (deployment.SchemaName == "public")
            {
                throw new ArgumentException("The studio schema is never deployed into public.", nameof(deployment));
            }

            bool created = deployment.CreateSchema && await CreateSchemaAsync(deployment, cancellationToken).ConfigureAwait(false);
            if (!deployment.CreateSchema && !await SchemaExistsAsync(deployment.ConnectionString, deployment.SchemaName, cancellationToken).ConfigureAwait(false))
            {
                throw new StudioSchemaException($"Schema '{deployment.SchemaName}' does not exist and creating it was not requested.");
            }

            string migrationConnectionString = StudioConnectionStrings.ForDeployment(
                deployment.ConnectionString, deployment.SchemaName, deployment.EditorRole);
            DbConnectionFactory factory = new(PostgreSqlDbProvider.Instance, migrationConnectionString);
            DatabaseMigrationHistoryStore history = new(factory);
            IReadOnlyList<string> all = StudioPartials.ListNames(deployment.PartialsDirectory);
            IReadOnlyDictionary<string, string> hashes = StudioPartials.ListHashes(deployment.PartialsDirectory);

            // DataManager's history store and migrator are synchronous; they run on the thread pool so callers stay async.
            ISet<string> before = await Task.Run(
                () =>
                {
                    history.EnsureHistoryTable();
                    return history.GetExecutedPartialNames(StudioPartials.MigrationTargetName);
                },
                cancellationToken).ConfigureAwait(false);
            await EnsureHashTableAsync(factory, cancellationToken).ConfigureAwait(false);
            await RefuseEditedPartialsAsync(factory, before, hashes, cancellationToken).ConfigureAwait(false);

            try
            {
                await Task.Run(
                    () => new DatabaseMigrator(history).ApplyPendingPartials(
                        new DatabaseMigrationTarget(StudioPartials.MigrationTargetName, deployment.PartialsDirectory, factory)),
                    cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                // Recorded even when a later partial failed, so the partials that did apply stay checkable.
                ISet<string> after = await Task.Run(() => history.GetExecutedPartialNames(StudioPartials.MigrationTargetName), CancellationToken.None)
                    .ConfigureAwait(false);
                await RecordHashesAsync(factory, after.Where(name => !before.Contains(name) && hashes.ContainsKey(name)), hashes, CancellationToken.None)
                    .ConfigureAwait(false);
            }

            return new StudioSchemaDeploymentResult
            {
                SchemaName = deployment.SchemaName,
                CreatedSchema = created,
                AppliedPartials = [.. all.Where(name => !before.Contains(name))],
                SkippedPartials = [.. all.Where(before.Contains)],
            };
        }

        internal static async Task<bool> SchemaExistsAsync(string connectionString, string schemaName, CancellationToken cancellationToken)
        {
            DbConnectionFactory factory = new(PostgreSqlDbProvider.Instance, StudioConnectionStrings.WithoutSearchPath(connectionString));
            await using DbConnection connection = factory.CreateConnection();
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
                "SELECT EXISTS (SELECT 1 FROM pg_namespace WHERE nspname = @SchemaName)",
                new { SchemaName = schemaName },
                cancellationToken: cancellationToken)).ConfigureAwait(false);
        }

        private static async Task<bool> CreateSchemaAsync(StudioSchemaDeployment deployment, CancellationToken cancellationToken)
        {
            if (await SchemaExistsAsync(deployment.ConnectionString, deployment.SchemaName, cancellationToken).ConfigureAwait(false))
            {
                return false;
            }

            DbConnectionFactory factory = new(PostgreSqlDbProvider.Instance, StudioConnectionStrings.WithoutSearchPath(deployment.ConnectionString));
            await using DbConnection connection = factory.CreateConnection();
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            // DDL takes no parameters; the name was checked as a safe lowercase identifier.
            await connection.ExecuteAsync(new CommandDefinition(
                $"CREATE SCHEMA IF NOT EXISTS {deployment.SchemaName}",
                cancellationToken: cancellationToken)).ConfigureAwait(false);
            return true;
        }

        private static async Task EnsureHashTableAsync(DbConnectionFactory factory, CancellationToken cancellationToken)
        {
            await using DbConnection connection = factory.CreateConnection();
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await connection.ExecuteAsync(new CommandDefinition(
                $"CREATE TABLE IF NOT EXISTS {StudioPartials.HashTableName} ("
                + "folder_name varchar(200) NOT NULL, partial_name varchar(260) NOT NULL, content_sha256 char(64) NOT NULL, "
                + "applied_date_time timestamptz NOT NULL DEFAULT now(), "
                + $"CONSTRAINT pk_{StudioPartials.HashTableName} PRIMARY KEY (folder_name, partial_name))",
                cancellationToken: cancellationToken)).ConfigureAwait(false);
        }

        private static async Task RefuseEditedPartialsAsync(
            DbConnectionFactory factory,
            ISet<string> applied,
            IReadOnlyDictionary<string, string> hashes,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<string> edited = await FindEditedAsync(factory, applied, hashes, cancellationToken).ConfigureAwait(false);
            if (edited.Count > 0)
            {
                throw new StudioSchemaException(
                    $"Refusing to deploy: applied partial(s) {string.Join(", ", edited)} changed since they were applied. "
                    + "An applied partial is never edited; put the change in a new, higher-numbered partial.");
            }
        }

        internal static async Task<IReadOnlyList<string>> FindEditedAsync(
            DbConnectionFactory factory,
            ISet<string> applied,
            IReadOnlyDictionary<string, string> hashes,
            CancellationToken cancellationToken)
        {
            await using DbConnection connection = factory.CreateConnection();
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            IEnumerable<(string Name, string Hash)> recorded = await connection.QueryAsync<(string, string)>(new CommandDefinition(
                $"SELECT partial_name, content_sha256 FROM {StudioPartials.HashTableName} WHERE folder_name = @Folder",
                new { Folder = StudioPartials.MigrationTargetName },
                cancellationToken: cancellationToken)).ConfigureAwait(false);
            return [.. recorded
                .Where(row => applied.Contains(row.Name) && hashes.TryGetValue(row.Name, out string? now) && now != row.Hash.Trim())
                .Select(row => row.Name)
                .Order(StringComparer.OrdinalIgnoreCase)];
        }

        private static async Task RecordHashesAsync(
            DbConnectionFactory factory,
            IEnumerable<string> names,
            IReadOnlyDictionary<string, string> hashes,
            CancellationToken cancellationToken)
        {
            await using DbConnection connection = factory.CreateConnection();
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            foreach (string name in names)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    $"INSERT INTO {StudioPartials.HashTableName} (folder_name, partial_name, content_sha256) "
                    + "VALUES (@Folder, @Name, @Hash) ON CONFLICT (folder_name, partial_name) DO NOTHING",
                    new { Folder = StudioPartials.MigrationTargetName, Name = name, Hash = hashes[name] },
                    cancellationToken: cancellationToken)).ConfigureAwait(false);
            }
        }
    }
}
