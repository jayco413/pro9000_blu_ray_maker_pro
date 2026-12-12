namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// One STN stream entry for a stream in the main-path clip (stream_type 1): its PID and attributes
    /// (bdmv-file-formats.md section 3.5).
    /// </summary>
    /// <param name="Pid">Transport stream PID in the clip.</param>
    /// <param name="Attributes">Coding type and attributes; must agree with the clip's CLPI.</param>
    public sealed record StreamEntry(ushort Pid, StreamAttributes Attributes);
}
