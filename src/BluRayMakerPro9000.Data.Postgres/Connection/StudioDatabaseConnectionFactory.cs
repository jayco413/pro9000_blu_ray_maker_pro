using JayCo413.DataManager.GeneralDatabase;
using JayCo413.DataManager.PostgreSql;

namespace BluRayMakerPro9000.Data.Postgres.Connection
{
    /// <summary>
    /// The DataManager connection factory for a studio database: PostgreSQL, with the studio schema first on the
    /// search path (the partials and repositories use unqualified names).
    /// </summary>
    public sealed class StudioDatabaseConnectionFactory : DbConnectionFactory
    {
        /// <summary>Creates a factory for a connection string whose search path names the studio schema.</summary>
        /// <exception cref="ArgumentException">The search path is missing or names <c>public</c>.</exception>
        public StudioDatabaseConnectionFactory(string connectionString)
            : base(PostgreSqlDbProvider.Instance, connectionString)
        {
            string schema = StudioConnectionStrings.SchemaOf(connectionString)
                ?? throw new ArgumentException("The studio connection string must name the studio schema as its search path.", nameof(connectionString));
            if (schema == "public")
            {
                throw new ArgumentException("The studio schema is never public.", nameof(connectionString));
            }

            SchemaName = StudioIdentifiers.RequireSafe(schema, "The schema name");
            Description = StudioConnectionStrings.Describe(connectionString);
            ConnectionString = connectionString;
        }

        /// <summary>Gets the studio schema: the first schema on the search path.</summary>
        public string SchemaName { get; }

        /// <summary>Gets where the factory connects, without credentials.</summary>
        public string Description { get; }

        /// <summary>Gets the connection string, for derived strings (deployment, status). Never log it.</summary>
        internal string ConnectionString { get; }
    }
}
