using BluRayMakerPro9000.Authoring.Graphics;

namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>
    /// Scheduling parameters of the menu-clip muxer. Defaults follow tsMuxeR where it has a value (600 s timeline
    /// start, PCR/PAT/PMT every 7000 ticks, SIT every 76900 ticks, 500 ms video lead) and conservative assumptions
    /// elsewhere; the per-PID rate caps stand in for the licensed T-STD leak rates (UNVERIFIED).
    /// </summary>
    /// <param name="FirstPts">PTS of the first video frame, 90 kHz (tsMuxeR starts at 54,000,000 = 600 s).</param>
    /// <param name="MuxRateBitsPerSecond">Rate at which transport packets are spaced (&lt;= 48 Mbit/s for a main TS).</param>
    /// <param name="AudioRateBitsPerSecond">Maximum burst rate of audio packets (MPEG-2 T-STD audio Rx is 2 Mbit/s).</param>
    /// <param name="GraphicsRateBitsPerSecond">Maximum burst rate of IG packets (UNVERIFIED; 16 Mbit/s assumed).</param>
    /// <param name="VideoMaxLeadTicks">How early a video frame may arrive before its DTS, 90 kHz.</param>
    /// <param name="AudioMaxLeadTicks">How early an audio frame may arrive before its PTS, 90 kHz.</param>
    /// <param name="PcrIntervalTicks">PCR (and PAT/PMT) repetition interval, 90 kHz (tsMuxeR M_PCR_DELTA).</param>
    /// <param name="SitIntervalTicks">SIT repetition interval, 90 kHz (tsMuxeR SIT_INTERVAL).</param>
    /// <param name="DecoderModel">IG decoder rate assumptions for segment timestamps.</param>
    public sealed record MenuClipMuxOptions(
        long FirstPts = 54_000_000,
        double MuxRateBitsPerSecond = 40e6,
        double AudioRateBitsPerSecond = 2e6,
        double GraphicsRateBitsPerSecond = 16e6,
        long VideoMaxLeadTicks = 45_000,
        long AudioMaxLeadTicks = 9_000,
        long PcrIntervalTicks = 7_000,
        long SitIntervalTicks = 76_900,
        IgDecoderModel? DecoderModel = null)
    {
        /// <summary>The default options.</summary>
        public static MenuClipMuxOptions Default { get; } = new();
    }
}
