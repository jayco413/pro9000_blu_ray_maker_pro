namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// Stream coding types shared by the MPLS STN table, the CLPI ProgramInfo and the PMT stream_type
    /// (libbluray <c>bdnav/bdparse.h</c>; docs/research/bdmv-file-formats.md section 3.5).
    /// </summary>
    public enum StreamCodingType
    {
        /// <summary>MPEG-2 video.</summary>
        Mpeg2Video = 0x02,

        /// <summary>H.264 / MPEG-4 AVC video.</summary>
        H264 = 0x1B,

        /// <summary>SMPTE VC-1 video.</summary>
        Vc1 = 0xEA,

        /// <summary>HDMV LPCM audio.</summary>
        Lpcm = 0x80,

        /// <summary>Dolby Digital (AC-3) audio.</summary>
        Ac3 = 0x81,

        /// <summary>DTS audio.</summary>
        Dts = 0x82,

        /// <summary>Dolby TrueHD audio.</summary>
        TrueHd = 0x83,

        /// <summary>Dolby Digital Plus audio.</summary>
        Eac3 = 0x84,

        /// <summary>Presentation Graphics (subtitles).</summary>
        PresentationGraphics = 0x90,

        /// <summary>Interactive Graphics (menus).</summary>
        InteractiveGraphics = 0x91,

        /// <summary>Text subtitles.</summary>
        TextSubtitle = 0x92,
    }
}
