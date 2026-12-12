namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// Assumed IG decoder rates used to derive segment DTS/PTS. The real Part 3 values are licensed and not
    /// public; interactive-graphics.md section 6 recommends assuming 64 Mbit/s for both object decoding and plane
    /// composition (half the commonly quoted 128 Mbit/s) to leave margin. libbluray ignores these timestamps, so
    /// they are only checked by hardware (UNVERIFIED).
    /// </summary>
    /// <remarks>
    /// Cross-checked 2026-12-02 (interactive-graphics.md section 6.1): the IG decoder patent EP1641259A1 gives
    /// Rd = 128 or 64 Mbit/s without fixing one, so 64 Mbit/s is the safe end; the PG model used by tsMuxeR and
    /// SUPer has a 1 MiB coded data buffer, a 4 MiB object buffer and a DTS lead of at most one second. The buffer
    /// limits below apply those PG values to IG, which is stricter than the 16 MB IG object buffer quoted elsewhere.
    /// </remarks>
    /// <param name="ObjectDecodeBitsPerSecond">Rate at which decoded object pixels (8 bits each) are produced.</param>
    /// <param name="PlaneCompositionBitsPerSecond">Rate at which the IG plane is (re)composed.</param>
    public sealed record IgDecoderModel(double ObjectDecodeBitsPerSecond = 64e6, double PlaneCompositionBitsPerSecond = 64e6)
    {
        /// <summary>The default conservative model.</summary>
        public static IgDecoderModel Conservative { get; } = new();

        /// <summary>Coded data buffer size: a whole display set must fit (1 MiB, SUPer codec.md / BluFlow).</summary>
        public const int CodedDataBufferBytes = 1 << 20;

        /// <summary>Decoded object buffer budget, 8 bits per pixel (4 MiB, the PG value; IG is quoted at 16 MB).</summary>
        public const int ObjectBufferBytes = 4 << 20;

        /// <summary>Longest allowed distance from a segment's DTS to its presentation (1 s, PG rule PTS - 90000 &lt; DTS).</summary>
        public const long MaxDecodeLeadTicks = 90000;

        /// <summary>Decode duration of a w x h object in 90 kHz ticks.</summary>
        public long ObjectDecodeTicks(int width, int height)
            => (long)Math.Ceiling(90000.0 * 8.0 * width * height / ObjectDecodeBitsPerSecond);

        /// <summary>Composition duration of a w x h plane in 90 kHz ticks.</summary>
        public long PlaneCompositionTicks(int width, int height)
            => (long)Math.Ceiling(90000.0 * 8.0 * width * height / PlaneCompositionBitsPerSecond);
    }
}
