using BluRayMakerPro9000.Authoring.Bdmv;

namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>The graphics of one menu (one ICS): plane size, frame rate and pages.</summary>
    /// <param name="Width">IG plane width (the menu video width).</param>
    /// <param name="Height">IG plane height.</param>
    /// <param name="FrameRate">Video frame-rate code of the menu clip.</param>
    /// <param name="Pages">Pages; page 0 first.</param>
    /// <param name="UiModel">Always-on (main menus) or pop-up.</param>
    public sealed record MenuArtwork(
        ushort Width,
        ushort Height,
        FrameRate FrameRate,
        IReadOnlyList<PageArtwork> Pages,
        IgUserInterfaceModel UiModel = IgUserInterfaceModel.AlwaysOn);
}
