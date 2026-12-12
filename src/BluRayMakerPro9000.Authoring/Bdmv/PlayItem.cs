namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>One PlayItem: a time range of a clip plus its stream table (bdmv-file-formats.md section 3.4).</summary>
    /// <param name="ClipName">5-digit clip name ("00001" for CLIPINF/00001.clpi and STREAM/00001.m2ts).</param>
    /// <param name="InTime">IN_time in 45 kHz units (PTS / 2).</param>
    /// <param name="OutTime">OUT_time in 45 kHz units (end of the last frame).</param>
    /// <param name="Streams">The STN table.</param>
    /// <param name="Connection">Connection to the previous item.</param>
    /// <param name="UoMask">User operations prohibited during the item.</param>
    /// <param name="Still">Still mode at the end of the item.</param>
    /// <param name="StillTime">Still time in seconds when <paramref name="Still"/> is <see cref="StillMode.Timed"/>.</param>
    public sealed record PlayItem(
        string ClipName,
        uint InTime,
        uint OutTime,
        StreamNumberTable Streams,
        ConnectionCondition Connection = ConnectionCondition.NonSeamless,
        UoMask UoMask = default,
        StillMode Still = StillMode.None,
        ushort StillTime = 0);
}
