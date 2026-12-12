using BluRayMakerPro9000.Domain.Validation;

namespace BluRayMakerPro9000.AppSupport.Services
{
    /// <summary>
    /// A change was refused because it would make the project invalid; nothing was stored.
    /// </summary>
    public sealed class StudioValidationException : Exception
    {
        /// <summary>Creates the exception for the given errors.</summary>
        public StudioValidationException(IReadOnlyList<ValidationIssue> issues)
            : base("The change was refused: " + string.Join(" ", (issues ?? []).Select(issue => $"{issue.Path}: {issue.Message}")))
        {
            Issues = issues ?? [];
        }

        /// <summary>Gets the errors that refused the change.</summary>
        public IReadOnlyList<ValidationIssue> Issues { get; }
    }
}
