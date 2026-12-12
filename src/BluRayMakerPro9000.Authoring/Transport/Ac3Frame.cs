namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>One AC-3 sync frame (1536 samples) located in an elementary stream.</summary>
    /// <param name="Offset">Byte offset of the sync word.</param>
    /// <param name="Length">Frame length in bytes.</param>
    /// <param name="BitRateCode">frmsizecod &gt;&gt; 1 (ATSC A/52 Table 5.18 row).</param>
    /// <param name="Bsid">Bitstream id (8 for AC-3).</param>
    /// <param name="Bsmod">Bitstream mode.</param>
    /// <param name="Acmod">Audio coding mode (2 = 2/0 stereo, 7 = 3/2).</param>
    /// <param name="LfeOn">Whether the LFE channel is present.</param>
    public sealed record Ac3Frame(int Offset, int Length, int BitRateCode, int Bsid, int Bsmod, int Acmod, bool LfeOn)
    {
        /// <summary>Samples per frame.</summary>
        public const int SamplesPerFrame = 1536;

        /// <summary>Frame duration in 90 kHz ticks at 48 kHz (1536 / 48000 s).</summary>
        public const int DurationTicks = 2880;
    }
}
