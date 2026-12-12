using BluRayMakerPro9000.Authoring.Binary;
using BluRayMakerPro9000.Authoring.Bdmv;

namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>
    /// PSI sections of a BDMV clip: PAT, PMT and SIT, each fitting one transport packet (ISO/IEC 13818-1 2.4.4;
    /// layout and descriptors copied from tsMuxeR's BD output, bdmv-file-formats.md section 6).
    /// </summary>
    public static class ProgramTables
    {
        /// <summary>
        /// The SIT section tsMuxeR writes verbatim (<c>DefaultSitTableOne</c> in tsMuxer.cpp, pointer field
        /// excluded): a partial-TS descriptor with a 48 Mbit/s peak rate and service 1.
        /// </summary>
        private static readonly byte[] SitSection =
        [
            0x7F, 0xF0, 0x19, 0xFF, 0xFF, 0xC1, 0x00, 0x00, 0xF0, 0x0A, 0x63, 0x08, 0xC1, 0xD4, 0xC0, 0xFF, 0xFF, 0xFF,
            0xFF, 0xFF, 0x00, 0x01, 0x80, 0x00, 0x03, 0x00, 0x38, 0x6D,
        ];

        /// <summary>The PAT payload (pointer field + section): program 0 = SIT network PID 0x1F, program 1 = PMT 0x100.</summary>
        public static byte[] Pat()
        {
            BitWriter section = new();
            section.Write(0x00, 8);  // table_id
            section.Write(0xB0 << 8, 16); // syntax 1, '0', reserved '11', length patched
            section.Write(0, 16);    // transport_stream_id
            section.Write(0xC1, 8);  // reserved, version 0, current_next 1
            section.Write(0, 8);
            section.Write(0, 8);
            section.Write(0, 16);
            section.Write(0xE000 | HdmvPids.Sit, 16);
            section.Write(1, 16);
            section.Write(0xE000 | HdmvPids.Pmt, 16);
            return FinishSection(section);
        }

        /// <summary>The PMT payload for program 1 with the HDMV registration and copy-control program descriptors.</summary>
        public static byte[] Pmt(IReadOnlyList<PmtStream> streams, ushort pcrPid = HdmvPids.Pcr)
        {
            ArgumentNullException.ThrowIfNull(streams);
            BitWriter section = new();
            section.Write(0x02, 8);
            section.Write(0xB0 << 8, 16);
            section.Write(1, 16);    // program_number
            section.Write(0xC1, 8);
            section.Write(0, 8);
            section.Write(0, 8);
            section.Write(0xE000u | pcrPid, 16);
            byte[] programDescriptors = [0x05, 0x04, (byte)'H', (byte)'D', (byte)'M', (byte)'V', 0x88, 0x04, 0x0F, 0xFF, 0xFC, 0xFC];
            section.Write(0xF000u | (uint)programDescriptors.Length, 16);
            section.WriteBytes(programDescriptors);
            foreach (PmtStream stream in streams)
            {
                section.Write(stream.StreamType, 8);
                section.Write(0xE000u | stream.Pid, 16);
                section.Write(0xF000u | (uint)stream.Descriptors.Length, 16);
                section.WriteBytes(stream.Descriptors);
            }

            return FinishSection(section);
        }

        /// <summary>The SIT payload (pointer field + tsMuxeR's fixed section).</summary>
        public static byte[] Sit() => [0x00, .. SitSection];

        /// <summary>The SIT section without the pointer field (exposed for CRC verification).</summary>
        public static byte[] SitSectionBytes() => [.. SitSection];

        /// <summary>
        /// The HDMV video registration descriptor tsMuxeR attaches to H.264 streams:
        /// <c>05 08 'HDMV' FF 1B &lt;format|rate&gt; &lt;aspect|0xF&gt;</c>.
        /// </summary>
        public static byte[] HdmvVideoDescriptor(VideoFormat format, FrameRate rate, AspectRatio aspect)
        {
            return
            [
                0x05, 0x08, (byte)'H', (byte)'D', (byte)'M', (byte)'V', 0xFF, (byte)StreamCodingType.H264,
                (byte)(((int)format << 4) | (int)rate), (byte)(((int)aspect << 4) | 0x0F),
            ];
        }

        /// <summary>
        /// The AC-3 registration + audio descriptors tsMuxeR attaches to AC-3 streams:
        /// <c>05 04 'AC-3'</c> and <c>81 04 &lt;srate|bsid&gt; &lt;bitrate|surround&gt; &lt;bsmod|nch|full&gt; &lt;lang&gt;</c>.
        /// </summary>
        public static byte[] Ac3Descriptors(Ac3Frame frame)
        {
            ArgumentNullException.ThrowIfNull(frame);
            return
            [
                0x05, 0x04, (byte)'A', (byte)'C', (byte)'-', (byte)'3',
                0x81, 0x04, (byte)frame.Bsid, (byte)(frame.BitRateCode << 2), (byte)((frame.Bsmod << 5) | (frame.Acmod << 1)), 0x00,
            ];
        }

        private static byte[] FinishSection(BitWriter section)
        {
            byte[] body = section.ToArray();
            int sectionLength = body.Length - 3 + 4; // bytes after the length field, including the CRC
            body[1] = (byte)(0xB0 | (sectionLength >> 8));
            body[2] = (byte)sectionLength;
            uint crc = Crc32Mpeg2.Compute(body);
            return [0x00, .. body, (byte)(crc >> 24), (byte)(crc >> 16), (byte)(crc >> 8), (byte)crc];
        }
    }
}
