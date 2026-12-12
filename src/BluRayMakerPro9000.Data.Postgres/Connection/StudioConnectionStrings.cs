using Npgsql;

namespace BluRayMakerPro9000.Data.Postgres.Connection
{
    /// <summary>
    /// Derives the connection strings that deployment and status checks need from a studio connection string, and
    /// describes a connection string without its credentials.
    /// </summary>
    public static class StudioConnectionStrings
    {
        /// <summary>
        /// Returns <paramref name="connectionString"/> with <paramref name="schemaName"/> alone on the search path and,
        /// when given, the editor role as the setting <c>bluray_studio.editor_role</c> that partial 090 grants to.
        /// Existing startup options (the actor) are kept.
        /// </summary>
        public static string ForDeployment(string connectionString, string schemaName, string? editorRole)
        {
            NpgsqlConnectionStringBuilder builder = new(connectionString)
            {
                SearchPath = StudioIdentifiers.RequireSafe(schemaName, "The schema name"),
                IncludeErrorDetail = true,
            };
            if (!string.IsNullOrWhiteSpace(editorRole))
            {
                string option = $"-c bluray_studio.editor_role={StudioIdentifiers.RequireSafe(editorRole, "The editor role")}";
                builder.Options = string.IsNullOrWhiteSpace(builder.Options) ? option : $"{builder.Options} {option}";
            }

            return builder.ConnectionString;
        }

        /// <summary>Returns <paramref name="connectionString"/> with no search path, for statements outside the schema.</summary>
        public static string WithoutSearchPath(string connectionString)
        {
            NpgsqlConnectionStringBuilder builder = new(connectionString) { SearchPath = null };
            return builder.ConnectionString;
        }

        /// <summary>Returns the first schema on the search path, or <c>null</c>.</summary>
        public static string? SchemaOf(string connectionString)
        {
            string? searchPath = new NpgsqlConnectionStringBuilder(connectionString).SearchPath;
            return string.IsNullOrWhiteSpace(searchPath) ? null : searchPath.Split(',')[0].Trim();
        }

        /// <summary>Describes where a connection string points (host, port, database, user, schema), never the password.</summary>
        public static string Describe(string connectionString)
        {
            NpgsqlConnectionStringBuilder builder = new(connectionString);
            return $"postgresql://{builder.Username}@{builder.Host}:{builder.Port}/{builder.Database} (schema {builder.SearchPath ?? "default"})";
        }
    }
}
