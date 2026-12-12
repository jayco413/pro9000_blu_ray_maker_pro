namespace BluRayMakerPro9000.Authoring.Tests.TestSupport
{
    /// <summary>
    /// A port of the PES reassembly in libbluray 1.5.2 <c>decoders/m2ts_demux.c</c> for one PID: a PES is emitted
    /// only when the received payload length equals PES_packet_length, and the header must sit in one packet.
    /// </summary>
    internal static class M2tsDemuxer
    {
        public sealed record Pes(byte[] Payload, long? Pts, long? Dts, int FirstSpn);

        public static List<Pes> Demux(byte[] m2ts, ushort pid)
        {
            if (m2ts.Length % 6144 != 0)
            {
                throw new InvalidDataException("m2ts is not 6144-byte aligned");
            }

            List<Pes> result = [];
            List<byte>? buffer = null;
            int expected = 0;
            long? pts = null, dts = null;
            int firstSpn = 0;
            for (int spn = 0; spn < m2ts.Length / 192; spn++)
            {
                int p = spn * 192;
                if (m2ts[p + 4] != 0x47)
                {
                    throw new InvalidDataException($"missing sync byte at SPN {spn}");
                }

                bool pusi = (m2ts[p + 5] & 0x40) != 0;
                int packetPid = ((m2ts[p + 5] & 0x1F) << 8) | m2ts[p + 6];
                bool payload = (m2ts[p + 7] & 0x10) != 0;
                int payloadOffset = (m2ts[p + 7] & 0x20) != 0 ? m2ts[p + 8] + 5 : 4;
                if (packetPid != pid || !payload || payloadOffset >= 188)
                {
                    continue;
                }

                ReadOnlySpan<byte> data = m2ts.AsSpan(p + 4 + payloadOffset, 188 - payloadOffset);
                if (pusi)
                {
                    if (buffer is not null)
                    {
                        throw new InvalidDataException($"PES length mismatch: have {buffer.Count}, expected {expected}");
                    }

                    if (data[0] != 0 || data[1] != 0 || data[2] != 1)
                    {
                        throw new InvalidDataException("invalid PES start code");
                    }

                    int pesLength = (data[4] << 8) | data[5];
                    int headerLength = 9 + data[8];
                    pts = (data[7] & 0x80) != 0 ? ParseTimestamp(data[9..]) : null;
                    dts = (data[7] & 0x40) != 0 ? ParseTimestamp(data[14..]) : null;
                    expected = pesLength + 6 - headerLength;
                    buffer = [.. data[headerLength..]];
                    firstSpn = spn;
                }
                else
                {
                    if (buffer is null)
                    {
                        continue;
                    }

                    buffer.AddRange(data.ToArray());
                }

                if (buffer.Count == expected)
                {
                    result.Add(new Pes([.. buffer], pts, dts, firstSpn));
                    buffer = null;
                }
            }

            if (buffer is not null)
            {
                throw new InvalidDataException("truncated PES at end of clip");
            }

            return result;
        }

        private static long ParseTimestamp(ReadOnlySpan<byte> p)
        {
            return ((long)(p[0] & 0x0E) << 29) | ((long)p[1] << 22) | ((long)(p[2] & 0xFE) << 14) | ((long)p[3] << 7) | ((long)(p[4] & 0xFE) >> 1);
        }
    }
}
