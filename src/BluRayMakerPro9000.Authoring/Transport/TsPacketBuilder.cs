namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>
    /// Splits payloads into 188-byte transport packets (ISO/IEC 13818-1 2.4.3.2). Continuity counters are kept by
    /// the caller-owned <see cref="ContinuityCounters"/> so the builder itself holds no state.
    /// </summary>
    public static class TsPacketBuilder
    {
        /// <summary>Transport packet size.</summary>
        public const int PacketSize = 188;

        /// <summary>
        /// Packetizes a PES packet or PSI section. The first packet has payload_unit_start_indicator set; the last is
        /// filled with adaptation-field stuffing, never payload stuffing (libbluray counts every payload byte).
        /// </summary>
        public static IReadOnlyList<byte[]> Packetize(ushort pid, ReadOnlySpan<byte> payload, ContinuityCounters counters)
        {
            ArgumentNullException.ThrowIfNull(counters);
            List<byte[]> packets = [];
            int offset = 0;
            do
            {
                int remaining = payload.Length - offset;
                int chunk = Math.Min(remaining, 184);
                byte[] packet = new byte[PacketSize];
                packet[0] = 0x47;
                packet[1] = (byte)((offset == 0 ? 0x40 : 0) | (pid >> 8));
                packet[2] = (byte)pid;
                int position = 4;
                if (chunk < 184)
                {
                    int adaptationLength = 183 - chunk;
                    packet[3] = (byte)(0x30 | counters.Next(pid));
                    packet[4] = (byte)adaptationLength;
                    if (adaptationLength > 0)
                    {
                        packet[5] = 0x00; // no flags
                        packet.AsSpan(6, adaptationLength - 1).Fill(0xFF);
                    }

                    position = 5 + adaptationLength;
                }
                else
                {
                    packet[3] = (byte)(0x10 | counters.Next(pid));
                }

                payload.Slice(offset, chunk).CopyTo(packet.AsSpan(position));
                packets.Add(packet);
                offset += chunk;
            }
            while (offset < payload.Length);

            return packets;
        }

        /// <summary>
        /// One PSI packet (pointer field + section) padded with 0xFF after the section, as tsMuxeR writes PAT, PMT
        /// and SIT (ISO/IEC 13818-1 2.4.4: stuffing bytes may follow a section).
        /// </summary>
        public static byte[] PsiPacket(ushort pid, ReadOnlySpan<byte> pointerAndSection, ContinuityCounters counters)
        {
            ArgumentNullException.ThrowIfNull(counters);
            if (pointerAndSection.Length > 184)
            {
                throw new ArgumentException("A PSI section must fit one packet.", nameof(pointerAndSection));
            }

            byte[] packet = new byte[PacketSize];
            packet[0] = 0x47;
            packet[1] = (byte)(0x40 | (pid >> 8));
            packet[2] = (byte)pid;
            packet[3] = (byte)(0x10 | counters.Next(pid));
            pointerAndSection.CopyTo(packet.AsSpan(4));
            packet.AsSpan(4 + pointerAndSection.Length).Fill(0xFF);
            return packet;
        }

        /// <summary>
        /// An adaptation-field-only packet carrying a PCR (27 MHz clock value), as tsMuxeR writes on its separate PCR PID.
        /// Adaptation-only packets do not advance the continuity counter.
        /// </summary>
        public static byte[] Pcr(ushort pid, long clock27MHz, ContinuityCounters counters)
        {
            ArgumentNullException.ThrowIfNull(counters);
            long baseValue = (clock27MHz / 300) & 0x1FFFFFFFFL;
            long extension = clock27MHz % 300;
            byte[] packet = new byte[PacketSize];
            packet[0] = 0x47;
            packet[1] = (byte)(pid >> 8);
            packet[2] = (byte)pid;
            packet[3] = (byte)(0x20 | counters.Current(pid));
            packet[4] = 183;
            packet[5] = 0x10; // PCR_flag
            packet[6] = (byte)(baseValue >> 25);
            packet[7] = (byte)(baseValue >> 17);
            packet[8] = (byte)(baseValue >> 9);
            packet[9] = (byte)(baseValue >> 1);
            packet[10] = (byte)(((baseValue & 1) << 7) | 0x7E | (extension >> 8));
            packet[11] = (byte)extension;
            packet.AsSpan(12).Fill(0xFF);
            return packet;
        }

        /// <summary>A null packet (PID 0x1FFF) used to pad the clip to a 6144-byte aligned unit.</summary>
        public static byte[] Null()
        {
            byte[] packet = new byte[PacketSize];
            packet[0] = 0x47;
            packet[1] = 0x1F;
            packet[2] = 0xFF;
            packet[3] = 0x10;
            packet.AsSpan(4).Fill(0xFF);
            return packet;
        }
    }
}
