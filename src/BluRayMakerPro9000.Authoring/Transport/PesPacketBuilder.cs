namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>
    /// Builds PES packets for the three stream kinds of a menu clip (ISO/IEC 13818-1 2.4.3.6; BD conventions from
    /// tsMuxeR, bdmv-file-formats.md section 6).
    /// </summary>
    public static class PesPacketBuilder
    {
        /// <summary>H.264 video stream_id.</summary>
        public const byte VideoStreamId = 0xE0;

        /// <summary>private_stream_1: LPCM, PG and IG.</summary>
        public const byte PrivateStream1 = 0xBD;

        /// <summary>extended_stream_id used for AC-3 in BD mode (tsMuxeR new-style audio PES, on by default for BD).</summary>
        public const byte ExtendedStreamId = 0xFD;

        // marker '10', data_alignment_indicator 1: every PES starts with an access unit / sync frame / segment.
        private const byte FlagsAligned = 0x84;

        /// <summary>
        /// Video PES with PES_packet_length 0 (unbounded, allowed for video and what tsMuxeR writes). Writes DTS only
        /// when it differs from PTS.
        /// </summary>
        public static byte[] Video(ReadOnlySpan<byte> accessUnit, long pts, long dts)
        {
            bool withDts = dts != pts;
            List<byte> header = [0, 0, 1, VideoStreamId, 0, 0, FlagsAligned, (byte)(withDts ? 0xC0 : 0x80), (byte)(withDts ? 10 : 5)];
            AppendTimestamp(header, withDts ? 0x3 : 0x2, pts);
            if (withDts)
            {
                AppendTimestamp(header, 0x1, dts);
            }

            return [.. header, .. accessUnit];
        }

        /// <summary>
        /// AC-3 PES as tsMuxeR writes it for Blu-ray: stream_id 0xFD with a PES extension carrying
        /// stream_id_extension 0x71 (tsMuxeR <c>AC3StreamReader::writePESExtension</c>).
        /// </summary>
        public static byte[] Ac3(ReadOnlySpan<byte> frames, long pts)
        {
            List<byte> header = [0, 0, 1, ExtendedStreamId, 0, 0, FlagsAligned, 0x81, 8];
            AppendTimestamp(header, 0x2, pts);
            header.AddRange([0x01, 0x81, 0x71]);
            return Finish(header, frames);
        }

        /// <summary>
        /// One graphics segment in a private_stream_1 PES. PES_packet_length must be exact: libbluray emits a graphics
        /// PES only when the received length equals it (m2ts_demux.c). PTS and DTS are written when they differ; when
        /// they are equal (PDS, END) only the PTS is written (PTS_DTS_flags '10'), as ISO/IEC 13818-1 expects (a DTS
        /// equal to the PTS is implied) and strict decoders prefer.
        /// </summary>
        public static byte[] Graphics(ReadOnlySpan<byte> segment, long pts, long dts)
        {
            if (pts == dts)
            {
                List<byte> ptsOnly = [0, 0, 1, PrivateStream1, 0, 0, FlagsAligned, 0x80, 5];
                AppendTimestamp(ptsOnly, 0x2, pts);
                return Finish(ptsOnly, segment);
            }

            List<byte> header = [0, 0, 1, PrivateStream1, 0, 0, FlagsAligned, 0xC0, 10];
            AppendTimestamp(header, 0x3, pts);
            AppendTimestamp(header, 0x1, dts);
            return Finish(header, segment);
        }

        private static byte[] Finish(List<byte> header, ReadOnlySpan<byte> payload)
        {
            int length = header.Count - 6 + payload.Length;
            if (length > 0xFFFF)
            {
                throw new ArgumentException($"PES payload of {payload.Length} bytes exceeds PES_packet_length.", nameof(payload));
            }

            header[4] = (byte)(length >> 8);
            header[5] = (byte)length;
            return [.. header, .. payload];
        }

        private static void AppendTimestamp(List<byte> output, int prefix, long timestamp)
        {
            if (timestamp < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(timestamp), timestamp, "Timestamps cannot be negative.");
            }

            long ts = timestamp & 0x1FFFFFFFFL;
            output.Add((byte)((prefix << 4) | (int)((ts >> 29) & 0x0E) | 1));
            output.Add((byte)(ts >> 22));
            output.Add((byte)(((ts >> 14) & 0xFE) | 1));
            output.Add((byte)(ts >> 7));
            output.Add((byte)(((ts << 1) & 0xFE) | 1));
        }
    }
}
