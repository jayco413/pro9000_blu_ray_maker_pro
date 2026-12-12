using BluRayMakerPro9000.Authoring.Bdmv;

namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>A muxed BDAV clip and the clip information describing it.</summary>
    /// <param name="M2ts">The .m2ts bytes (192-byte source packets, 6144-byte aligned).</param>
    /// <param name="ClipInfo">The matching CLPI content.</param>
    /// <param name="Streams">STN entries for a PlayItem playing this clip (video, audio, IG #1).</param>
    /// <param name="PrerollTicks">Time from the first packet to the first PTS, 90 kHz.</param>
    /// <param name="MinimumDeadlineMarginTicks">Smallest margin between a PES arriving and its DTS, 90 kHz.</param>
    public sealed record MuxedClip(
        byte[] M2ts,
        ClipInfo ClipInfo,
        StreamNumberTable Streams,
        long PrerollTicks,
        long MinimumDeadlineMarginTicks);
}
