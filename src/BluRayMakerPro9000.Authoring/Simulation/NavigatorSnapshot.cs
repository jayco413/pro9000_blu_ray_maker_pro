namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>The simulated player's state after a step.</summary>
    /// <param name="Mode">What the player is doing.</param>
    /// <param name="MenuIndex">Index of the menu shown (menu mode only).</param>
    /// <param name="MenuId">Id of the menu shown (menu mode only).</param>
    /// <param name="PageId">Page shown (menu mode only).</param>
    /// <param name="SelectedButtonId">Selected menu button (menu mode only), or null when none is valid.</param>
    /// <param name="ActivatedButtonId">Button drawn activated (the last one activated in this step), or null.</param>
    /// <param name="Playback">The title being played (title mode only).</param>
    public sealed record NavigatorSnapshot(
        PlayerMode Mode,
        int? MenuIndex,
        string? MenuId,
        int? PageId,
        int? SelectedButtonId,
        int? ActivatedButtonId,
        PlaybackState? Playback);
}
