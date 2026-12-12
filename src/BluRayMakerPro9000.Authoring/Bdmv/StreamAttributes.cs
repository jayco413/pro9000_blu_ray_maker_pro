namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// Coding type and attributes of one elementary stream, as written in the MPLS STN stream_attributes() and
    /// the CLPI StreamCodingInfo (bdmv-file-formats.md sections 3.5 and 4.4).
    /// </summary>
    /// <param name="CodingType">Stream coding type.</param>
    /// <param name="VideoFormat">Video format (video streams only).</param>
    /// <param name="FrameRate">Frame rate (video streams only).</param>
    /// <param name="AspectRatio">Aspect ratio (video streams only; CLPI only).</param>
    /// <param name="AudioPresentation">Channel layout (audio streams only).</param>
    /// <param name="SamplingFrequency">Sampling frequency (audio streams only).</param>
    /// <param name="Language">ISO 639-2 language code (audio and graphics streams).</param>
    public sealed record StreamAttributes(
        StreamCodingType CodingType,
        VideoFormat VideoFormat = VideoFormat.Unspecified,
        FrameRate FrameRate = FrameRate.Unspecified,
        AspectRatio AspectRatio = AspectRatio.Unspecified,
        AudioPresentationType AudioPresentation = AudioPresentationType.Unspecified,
        SamplingFrequency SamplingFrequency = SamplingFrequency.Unspecified,
        string Language = "und")
    {
        /// <summary>Gets whether the stream is a video stream.</summary>
        public bool IsVideo => CodingType is StreamCodingType.H264 or StreamCodingType.Mpeg2Video or StreamCodingType.Vc1;

        /// <summary>Gets whether the stream is a primary audio stream.</summary>
        public bool IsAudio => (int)CodingType is >= 0x80 and <= 0x86;

        /// <summary>Gets whether the stream is a PG or IG graphics stream.</summary>
        public bool IsGraphics => CodingType is StreamCodingType.PresentationGraphics or StreamCodingType.InteractiveGraphics;

        /// <summary>Attributes of an H.264 video stream.</summary>
        public static StreamAttributes H264Video(VideoFormat format, FrameRate rate, AspectRatio aspect = AspectRatio.Ratio16By9)
            => new(StreamCodingType.H264, format, rate, aspect);

        /// <summary>Attributes of an audio stream.</summary>
        public static StreamAttributes Audio(
            StreamCodingType codingType, AudioPresentationType presentation, SamplingFrequency frequency, string language)
            => new(codingType, AudioPresentation: presentation, SamplingFrequency: frequency, Language: language);

        /// <summary>Attributes of an Interactive Graphics stream.</summary>
        public static StreamAttributes InteractiveGraphics(string language)
            => new(StreamCodingType.InteractiveGraphics, Language: language);

        /// <summary>Attributes of a Presentation Graphics stream.</summary>
        public static StreamAttributes PresentationGraphics(string language)
            => new(StreamCodingType.PresentationGraphics, Language: language);
    }
}
