namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>The folders the budget and build windows last used for one plan.</summary>
    /// <param name="ClipsFolder">The original tsMuxeR outputs (<c>&lt;clip&gt;_bd/BDMV</c>), read only.</param>
    /// <param name="BuiltDiscFolder">A built disc to measure in the budget, or null.</param>
    /// <param name="DiscFolder">Where the build writes the disc (BDMV and CERTIFICATE).</param>
    /// <param name="InFilmClipsFolder">Where the in-film menu injection writes its clip copies (and the build reads them).</param>
    internal sealed record PlanFolders(
        string? ClipsFolder = null,
        string? BuiltDiscFolder = null,
        string? DiscFolder = null,
        string? InFilmClipsFolder = null);
}
