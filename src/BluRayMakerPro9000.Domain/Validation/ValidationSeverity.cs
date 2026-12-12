namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// How serious a validation issue is.
    /// </summary>
    public enum ValidationSeverity
    {
        /// <summary>The project cannot be built as it is.</summary>
        Error,

        /// <summary>The project can be built, but something deserves a look (or a check could not run).</summary>
        Warning,
    }
}
