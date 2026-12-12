namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>One PG/IG segment with its decoder timestamps; each segment travels in its own PES packet.</summary>
    /// <param name="Bytes">The complete segment (type, length, payload).</param>
    /// <param name="Dts">Decoding time stamp, 90 kHz, relative to the display set's presentation time base.</param>
    /// <param name="Pts">Presentation time stamp, 90 kHz, same base.</param>
    public sealed record GraphicsSegment(byte[] Bytes, long Dts, long Pts)
    {
        /// <summary>Gets the segment_type byte.</summary>
        public byte SegmentType => Bytes[0];
    }
}
