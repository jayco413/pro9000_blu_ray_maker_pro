using System.Text.RegularExpressions;

namespace BluRayMakerPro9000.Domain.Values
{
    /// <summary>
    /// Rules for a project slug, the stable command-line name of a project (database constraint
    /// <c>ck_project_slug</c>: lowercase letters and digits in hyphen-separated words).
    /// </summary>
    public static partial class ProjectSlug
    {
        /// <summary>Gets the longest slug accepted.</summary>
        public const int MaximumLength = 64;

        /// <summary>Returns whether <paramref name="slug"/> is a valid slug.</summary>
        public static bool IsValid(string? slug)
        {
            return slug is not null && slug.Length <= MaximumLength && SlugPattern().IsMatch(slug);
        }

        /// <summary>Returns <paramref name="slug"/> when valid.</summary>
        /// <exception cref="FormatException">The slug is invalid.</exception>
        public static string Require(string? slug)
        {
            return IsValid(slug)
                ? slug!
                : throw new FormatException(
                    $"'{slug}' is not a valid project slug: use lowercase letters and digits in hyphen-separated words (e.g. sample-disc).");
        }

        [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
        private static partial Regex SlugPattern();
    }
}
