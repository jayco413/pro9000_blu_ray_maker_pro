namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// One problem found by validation.
    /// </summary>
    /// <param name="Severity">How serious it is.</param>
    /// <param name="Code">A stable machine-readable code, for example <c>chapter.outside-duration</c>.</param>
    /// <param name="Path">Where it is, for example <c>title 'Harbor Lights' chapter 3</c>.</param>
    /// <param name="Message">What is wrong and what to do.</param>
    public sealed record ValidationIssue(ValidationSeverity Severity, string Code, string Path, string Message)
    {
        /// <summary>Creates an error.</summary>
        public static ValidationIssue Error(string code, string path, string message)
        {
            return new ValidationIssue(ValidationSeverity.Error, code, path, message);
        }

        /// <summary>Creates a warning.</summary>
        public static ValidationIssue Warning(string code, string path, string message)
        {
            return new ValidationIssue(ValidationSeverity.Warning, code, path, message);
        }
    }
}
