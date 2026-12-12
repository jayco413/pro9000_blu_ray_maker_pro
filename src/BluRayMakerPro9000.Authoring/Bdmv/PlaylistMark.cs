namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>One PlayListMark (bdmv-file-formats.md section 3.6).</summary>
    /// <param name="Type">Entry mark (chapter) or link point.</param>
    /// <param name="PlayItemId">0-based PlayItem the mark belongs to.</param>
    /// <param name="TimeStamp">Mark time in 45 kHz on that item's clip timeline (between IN and OUT).</param>
    /// <param name="EntryEsPid">entry_ES_PID; 0xFFFF as tsMuxeR writes for entry marks.</param>
    /// <param name="Duration">Duration in 45 kHz; 0 lets the player derive it from the next mark.</param>
    public sealed record PlaylistMark(
        MarkType Type,
        ushort PlayItemId,
        uint TimeStamp,
        ushort EntryEsPid = 0xFFFF,
        uint Duration = 0);
}
