using BluRayMakerPro9000.Authoring.Bdmv;

namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// The interactive composition carried by an ICS (interactive-graphics.md section 3). Only the multiplexed
    /// stream model (IG inside the AV clip) is supported.
    /// </summary>
    /// <param name="Width">IG plane width (equals the video width).</param>
    /// <param name="Height">IG plane height.</param>
    /// <param name="FrameRate">Video frame-rate code (same codes as the MPLS).</param>
    /// <param name="Pages">Pages; page 0 must exist.</param>
    /// <param name="UiModel">Always-on or pop-up.</param>
    /// <param name="CompositionNumber">composition_number, incremented per display set.</param>
    /// <param name="State">composition_state; a menu clip carries one Epoch Start display set.</param>
    /// <param name="CompositionTimeOutPts">composition_time_out_pts; 0 (not implemented by libbluray, UNVERIFIED on hardware).</param>
    /// <param name="SelectionTimeOutPts">selection_time_out_pts; 0 = none.</param>
    /// <param name="UserTimeOutDuration">user_time_out_duration in 90 kHz ticks; 0 = none.</param>
    public sealed record InteractiveComposition(
        ushort Width,
        ushort Height,
        FrameRate FrameRate,
        IReadOnlyList<IgPage> Pages,
        IgUserInterfaceModel UiModel = IgUserInterfaceModel.AlwaysOn,
        ushort CompositionNumber = 0,
        CompositionState State = CompositionState.EpochStart,
        ulong CompositionTimeOutPts = 0,
        ulong SelectionTimeOutPts = 0,
        uint UserTimeOutDuration = 0);
}
