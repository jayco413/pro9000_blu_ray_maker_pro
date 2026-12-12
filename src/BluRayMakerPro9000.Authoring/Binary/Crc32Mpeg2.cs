namespace BluRayMakerPro9000.Authoring.Binary
{
    /// <summary>
    /// CRC-32/MPEG-2 (polynomial 0x04C11DB7, initial 0xFFFFFFFF, no reflection, no final XOR) used by every PSI
    /// section (PAT, PMT, SIT) of an MPEG-2 transport stream (ISO/IEC 13818-1 Annex A; tsMuxer
    /// <c>calculateCRC32</c>).
    /// </summary>
    public static class Crc32Mpeg2
    {
        private const uint Polynomial = 0x04C11DB7;

        /// <summary>Computes the CRC of <paramref name="data"/>.</summary>
        public static uint Compute(ReadOnlySpan<byte> data)
        {
            uint crc = 0xFFFFFFFF;
            foreach (byte b in data)
            {
                crc ^= (uint)b << 24;
                for (int bit = 0; bit < 8; bit++)
                {
                    crc = (crc & 0x80000000) != 0 ? (crc << 1) ^ Polynomial : crc << 1;
                }
            }

            return crc;
        }
    }
}
