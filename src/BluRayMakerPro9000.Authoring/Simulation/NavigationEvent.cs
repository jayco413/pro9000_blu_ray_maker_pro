namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>One thing that happened during a <see cref="NavigationStep"/>.</summary>
    /// <param name="Kind">What happened.</param>
    /// <param name="Description">A readable sentence.</param>
    /// <param name="ButtonId">The button concerned, if any.</param>
    /// <param name="MenuIndex">The menu concerned (index into the plan's menus), if any.</param>
    /// <param name="PageId">The page concerned, if any.</param>
    /// <param name="TitleNumber">The 1-based title concerned, if any.</param>
    /// <param name="Register">The general-purpose register concerned, if any.</param>
    /// <param name="Value">The register's new value, if any.</param>
    public sealed record NavigationEvent(
        NavigationEventKind Kind,
        string Description,
        int? ButtonId = null,
        int? MenuIndex = null,
        int? PageId = null,
        int? TitleNumber = null,
        int? Register = null,
        uint? Value = null);
}
