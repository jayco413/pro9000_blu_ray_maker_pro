namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>The contents of one PLAYLIST/xxxxx.mpls (bdmv-file-formats.md section 3).</summary>
    /// <param name="PlayItems">PlayItems in playback order (at least one).</param>
    /// <param name="Marks">PlayListMarks in time order; include an entry mark at the first IN_time.</param>
    /// <param name="UoMask">Playlist-level (AppInfo) UO mask.</param>
    public sealed record Playlist(
        IReadOnlyList<PlayItem> PlayItems,
        IReadOnlyList<PlaylistMark> Marks,
        UoMask UoMask = default);
}
