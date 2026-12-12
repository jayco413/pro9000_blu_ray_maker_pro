using BluRayMakerPro9000.Authoring.Bdmv;

namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>One menu page's buttons.</summary>
    /// <param name="PageId">page_id.</param>
    /// <param name="Buttons">Buttons (one BOG each).</param>
    /// <param name="DefaultSelectedButtonId">Button selected on entry; 0xFFFF = use PSR10 (keeps the selection across menu loops).</param>
    /// <param name="UoMask">User operations prohibited while the page is shown.</param>
    public sealed record PageArtwork(
        byte PageId,
        IReadOnlyList<ButtonArtwork> Buttons,
        ushort DefaultSelectedButtonId = 0xFFFF,
        UoMask UoMask = default);
}
