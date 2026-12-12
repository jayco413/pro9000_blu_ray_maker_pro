namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>
    /// Fixed BDMV transport stream PIDs (libbluray <c>decoders/hdmv_pids.h</c>; bdmv-file-formats.md section 3.5).
    /// </summary>
    public static class HdmvPids
    {
        /// <summary>Program association table.</summary>
        public const ushort Pat = 0x0000;

        /// <summary>Selection information table.</summary>
        public const ushort Sit = 0x001F;

        /// <summary>Program map table.</summary>
        public const ushort Pmt = 0x0100;

        /// <summary>PCR-only PID (tsMuxeR --no-pcr-on-video-pid).</summary>
        public const ushort Pcr = 0x1001;

        /// <summary>Primary video.</summary>
        public const ushort Video = 0x1011;

        /// <summary>First primary audio stream (0x1100-0x111F).</summary>
        public const ushort FirstAudio = 0x1100;

        /// <summary>First PG stream (0x1200-0x121F).</summary>
        public const ushort FirstPresentationGraphics = 0x1200;

        /// <summary>First IG stream (0x1400-0x141F).</summary>
        public const ushort FirstInteractiveGraphics = 0x1400;

        /// <summary>Null packets used for 6144-byte alignment.</summary>
        public const ushort Null = 0x1FFF;
    }
}
