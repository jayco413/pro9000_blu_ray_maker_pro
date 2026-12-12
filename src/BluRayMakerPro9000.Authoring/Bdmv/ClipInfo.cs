namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// The contents of one CLIPINF/xxxxx.clpi for a clip with one ATC sequence, one STC sequence and one program
    /// (bdmv-file-formats.md section 4).
    /// </summary>
    /// <param name="SourcePacketCount">number_of_source_packets = m2ts size / 192 (libbluray's end-of-clip SPN).</param>
    /// <param name="PresentationStart">First presentation time, 45 kHz (first PTS / 2).</param>
    /// <param name="PresentationEnd">End of presentation, 45 kHz (end of the last frame).</param>
    /// <param name="Streams">Streams of the program, video first.</param>
    /// <param name="EpMapPid">PID the EP_map describes (the video PID; libbluray only uses entry 0).</param>
    /// <param name="EpMap">Random-access points in ascending PTS/SPN order.</param>
    /// <param name="TsRecordingRate">TS_recording_rate in bytes per second (tsMuxeR: 6,000,000).</param>
    /// <param name="PcrPid">PCR PID.</param>
    /// <param name="ProgramMapPid">PMT PID.</param>
    /// <param name="ApplicationType">1 = Main TS for a main-path movie.</param>
    /// <param name="EpStreamType">EP_stream_type: 1 = video.</param>
    public sealed record ClipInfo(
        uint SourcePacketCount,
        uint PresentationStart,
        uint PresentationEnd,
        IReadOnlyList<ClipStream> Streams,
        ushort EpMapPid,
        IReadOnlyList<EpMapEntry> EpMap,
        uint TsRecordingRate = 6_000_000,
        ushort PcrPid = 0x1001,
        ushort ProgramMapPid = 0x0100,
        int ApplicationType = 1,
        int EpStreamType = 1);
}
