using System.Text.RegularExpressions;

namespace BluRayMakerPro9000.Data.Postgres.Connection
{
    /// <summary>
    /// Checks names that must be interpolated into SQL (schemas, roles), because DDL and GRANT take no parameters.
    /// </summary>
    public static partial class StudioIdentifiers
    {
        /// <summary>
        /// Returns <paramref name="name"/> when it is a safe lowercase PostgreSQL identifier (letters, digits,
        /// underscores, starting with a letter or underscore, at most 63 characters).
        /// </summary>
        /// <param name="name">The identifier.</param>
        /// <param name="what">What the identifier is, for the error message.</param>
        /// <exception cref="ArgumentException">The name is not a safe identifier.</exception>
        public static string RequireSafe(string? name, string what)
        {
            if (name is null || !SafeIdentifier().IsMatch(name))
            {
                throw new ArgumentException(
                    $"{what} '{name}' is not a safe lowercase identifier (a-z, 0-9, _; at most 63 characters).",
                    nameof(name));
            }

            return name;
        }

        [GeneratedRegex("^[a-z_][a-z0-9_]{0,62}$", RegexOptions.CultureInvariant)]
        private static partial Regex SafeIdentifier();
    }
}
