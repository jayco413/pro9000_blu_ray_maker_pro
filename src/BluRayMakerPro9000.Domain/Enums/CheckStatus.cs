namespace BluRayMakerPro9000.Domain.Enums
{
    /// <summary>
    /// Outcome of one validation check of a build (database <c>validation_result.check_status</c>).
    /// </summary>
    public enum CheckStatus
    {
        /// <summary>The check passed (<c>passed</c>).</summary>
        Passed,

        /// <summary>The check failed (<c>failed</c>).</summary>
        Failed,

        /// <summary>The check passed with a warning (<c>warning</c>).</summary>
        Warning,

        /// <summary>The check did not run (<c>skipped</c>).</summary>
        Skipped,

        /// <summary>The check needs a person (<c>manual</c>).</summary>
        Manual,
    }
}
