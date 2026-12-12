using BluRayMakerPro9000.Authoring.Bdmv;

namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// One IG page (interactive-graphics.md section 3.3). In/out effects are written empty; the writer does not
    /// support effect sequences yet.
    /// </summary>
    /// <param name="Id">page_id (0..254); page 0 must exist and is shown first.</param>
    /// <param name="PaletteId">PDS palette used by every button on the page.</param>
    /// <param name="BogGroups">Button overlap groups.</param>
    /// <param name="DefaultSelectedButtonId">Button selected on entry; 0xFFFF = use PSR10.</param>
    /// <param name="DefaultActivatedButtonId">Auto-activated at selection time-out; 0xFFFF = none/current (unused by libbluray).</param>
    /// <param name="UoMask">User operations prohibited while the page is shown.</param>
    /// <param name="Version">page_version_number.</param>
    /// <param name="AnimationFrameRateCode">0 = no animation.</param>
    public sealed record IgPage(
        byte Id,
        byte PaletteId,
        IReadOnlyList<ButtonOverlapGroup> BogGroups,
        ushort DefaultSelectedButtonId = 0xFFFF,
        ushort DefaultActivatedButtonId = 0xFFFF,
        UoMask UoMask = default,
        byte Version = 0,
        byte AnimationFrameRateCode = 0);
}
