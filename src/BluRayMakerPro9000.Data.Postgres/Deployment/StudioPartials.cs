using System.Security.Cryptography;
using System.Text;

namespace BluRayMakerPro9000.Data.Postgres.Deployment
{
    /// <summary>
    /// The schema partials this build ships (copied beside the assembly as <c>StudioDatabasePartials/*.sql</c>).
    /// </summary>
    public static class StudioPartials
    {
        /// <summary>The DataManager migration-history folder key of the studio schema.</summary>
        public const string MigrationTargetName = "bluraystudio";

        /// <summary>The table, beside DataManager's history, that records each applied partial's SHA-256.</summary>
        public const string HashTableName = "database_partial_hash";

        /// <summary>Gets the partials folder shipped beside the assembly.</summary>
        public static string DefaultDirectory => Path.Combine(AppContext.BaseDirectory, "StudioDatabasePartials");

        /// <summary>Lists the partial file names in application order (the order DataManager's loader uses).</summary>
        public static IReadOnlyList<string> ListNames(string directory)
        {
            return [.. new JayCo413.DataManager.Migration.SqlPartialLoader().LoadPartials(directory).Select(partial => partial.Name)];
        }

        /// <summary>
        /// Hashes each partial's text with SHA-256 after normalising line endings to LF, so a checkout with CRLF endings
        /// hashes the same as the committed file.
        /// </summary>
        public static IReadOnlyDictionary<string, string> ListHashes(string directory)
        {
            Dictionary<string, string> hashes = new(StringComparer.OrdinalIgnoreCase);
            foreach (JayCo413.DataManager.Migration.DatabasePartial partial in new JayCo413.DataManager.Migration.SqlPartialLoader().LoadPartials(directory))
            {
                string text = File.ReadAllText(partial.FilePath).Replace("\r\n", "\n", StringComparison.Ordinal);
                hashes[partial.Name] = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
            }

            return hashes;
        }
    }
}
