namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// The issues found by a validation run.
    /// </summary>
    public sealed record ValidationReport
    {
        /// <summary>Creates a report of the given issues.</summary>
        public ValidationReport(IEnumerable<ValidationIssue> issues)
        {
            ArgumentNullException.ThrowIfNull(issues);
            Issues = [.. issues];
        }

        /// <summary>Gets every issue, errors and warnings, in the order found.</summary>
        public IReadOnlyList<ValidationIssue> Issues { get; }

        /// <summary>Gets the errors.</summary>
        public IReadOnlyList<ValidationIssue> Errors => [.. Issues.Where(issue => issue.Severity == ValidationSeverity.Error)];

        /// <summary>Gets the warnings.</summary>
        public IReadOnlyList<ValidationIssue> Warnings => [.. Issues.Where(issue => issue.Severity == ValidationSeverity.Warning)];

        /// <summary>Gets whether there are no errors.</summary>
        public bool IsValid => Issues.All(issue => issue.Severity != ValidationSeverity.Error);
    }
}
