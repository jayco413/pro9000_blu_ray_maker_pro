namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// The STN_table of a PlayItem. Stream numbers are 1-based in list order, which is what PSR0/1/2 and
    /// SetStream refer to (bdmv-file-formats.md section 3.5).
    /// </summary>
    /// <param name="Video">Primary video streams (normally exactly one).</param>
    /// <param name="Audio">Primary audio streams.</param>
    /// <param name="PresentationGraphics">PG (subtitle) streams.</param>
    /// <param name="InteractiveGraphics">IG streams; the menu IG must be #1 (PSR0 defaults to 1).</param>
    public sealed record StreamNumberTable(
        IReadOnlyList<StreamEntry> Video,
        IReadOnlyList<StreamEntry> Audio,
        IReadOnlyList<StreamEntry> PresentationGraphics,
        IReadOnlyList<StreamEntry> InteractiveGraphics);
}
