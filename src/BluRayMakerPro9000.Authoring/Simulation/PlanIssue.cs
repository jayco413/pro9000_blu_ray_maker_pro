namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>One finding of <see cref="PlanValidator"/>.</summary>
    /// <param name="Severity">Warning or error.</param>
    /// <param name="Code">The rule broken.</param>
    /// <param name="Message">What is wrong and where, in a sentence.</param>
    /// <param name="MenuIndex">Index of the menu concerned, if any.</param>
    /// <param name="MenuId">Id of the menu concerned, if any.</param>
    /// <param name="PageId">Page concerned, if any.</param>
    /// <param name="ButtonId">Button concerned, if any.</param>
    public sealed record PlanIssue(
        PlanIssueSeverity Severity,
        PlanIssueCode Code,
        string Message,
        int? MenuIndex = null,
        string? MenuId = null,
        int? PageId = null,
        int? ButtonId = null);
}
