using System.Data.Common;
using Dapper;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Shared query helpers of the studio repositories: run a command on an open connection (optionally inside a
    /// transaction) and map rows with a <see cref="StudioRow"/> mapper.
    /// </summary>
    public abstract class StudioRepositoryBase : BaseRepository
    {
        /// <summary>Creates the repository on a DataManager connection factory.</summary>
        protected StudioRepositoryBase(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        internal static async Task<List<T>> QueryAsync<T>(
            DbConnection connection,
            DbTransaction? transaction,
            string sql,
            object? parameters,
            Func<StudioRow, T> map,
            CancellationToken cancellationToken)
        {
            List<T> rows = [];
            await using DbDataReader reader = await connection.ExecuteReaderAsync(
                new CommandDefinition(sql, parameters, transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
            StudioRow row = new(reader);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                rows.Add(map(row));
            }

            return rows;
        }

        internal static async Task<T?> QuerySingleOrDefaultAsync<T>(
            DbConnection connection,
            DbTransaction? transaction,
            string sql,
            object? parameters,
            Func<StudioRow, T> map,
            CancellationToken cancellationToken)
            where T : class
        {
            List<T> rows = await QueryAsync(connection, transaction, sql, parameters, map, cancellationToken).ConfigureAwait(false);
            return rows.Count == 0 ? null : rows[0];
        }

        /// <summary>Runs a query on a new connection.</summary>
        internal async Task<List<T>> QueryAsync<T>(string sql, object? parameters, Func<StudioRow, T> map, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await QueryAsync(connection, null, sql, parameters, map, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Runs a single-row query on a new connection.</summary>
        internal async Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters, Func<StudioRow, T> map, CancellationToken cancellationToken)
            where T : class
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await QuerySingleOrDefaultAsync(connection, null, sql, parameters, map, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Runs a statement on a new connection and returns the affected row count.</summary>
        internal async Task<int> ExecuteAsync(string sql, object? parameters, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await connection.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken)).ConfigureAwait(false);
        }

        /// <summary>
        /// After an update or delete guarded by <c>row_version</c> touched nothing, tells "gone" from "changed".
        /// </summary>
        internal async Task ThrowConflictOrNotFoundAsync(string table, string idColumn, Guid id, int expectedRowVersion, CancellationToken cancellationToken)
        {
            // Table and column names are compile-time constants of the calling repository.
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            bool exists = await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
                $"SELECT EXISTS (SELECT 1 FROM {table} WHERE {idColumn} = @Id)",
                new { Id = id },
                cancellationToken: cancellationToken)).ConfigureAwait(false);
            if (exists)
            {
                throw new ConcurrencyConflictException(table, id, expectedRowVersion);
            }

            throw new StudioRecordNotFoundException($"The {table} {id} does not exist.");
        }

        /// <summary>Converts an optional id: <see cref="Guid.Empty"/> means "let the database generate it".</summary>
        internal static Guid? IdOrNull(Guid id) => id == Guid.Empty ? null : id;

        /// <summary>Converts an optional timestamp to UTC for <c>timestamptz</c>.</summary>
        internal static DateTimeOffset? Utc(DateTimeOffset? value) => value?.ToUniversalTime();
    }
}
