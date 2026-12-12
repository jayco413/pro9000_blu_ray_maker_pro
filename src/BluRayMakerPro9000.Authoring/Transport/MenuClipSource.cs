using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;

namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>The elementary streams of one menu clip.</summary>
    /// <param name="Video">H.264 Annex B stream with AUDs, no B-frames, SPS/PPS repeated on every IDR.</param>
    /// <param name="VideoFormat">Video format code (must match the stream).</param>
    /// <param name="FrameRate">Frame-rate code; 1080i/480i use <see cref="FrameRate.Rate2997"/> (29.97 frames/s).</param>
    /// <param name="Ac3Audio">AC-3 48 kHz elementary stream (music or silence).</param>
    /// <param name="AudioLanguage">ISO 639-2 audio language.</param>
    /// <param name="Menu">The IG display set (one Epoch Start display set at the start of the clip).</param>
    /// <param name="MenuLanguage">ISO 639-2 IG language.</param>
    /// <param name="AspectRatio">Display aspect ratio.</param>
    public sealed record MenuClipSource(
        byte[] Video,
        VideoFormat VideoFormat,
        FrameRate FrameRate,
        byte[] Ac3Audio,
        string AudioLanguage,
        IgDisplaySet Menu,
        string MenuLanguage,
        AspectRatio AspectRatio = AspectRatio.Ratio16By9);
}
