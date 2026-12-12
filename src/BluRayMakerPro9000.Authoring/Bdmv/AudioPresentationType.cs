namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>audio_presentation_type codes (libbluray <c>bdparse.h</c>).</summary>
    public enum AudioPresentationType
    {
        /// <summary>Not specified.</summary>
        Unspecified = 0,

        /// <summary>Mono.</summary>
        Mono = 1,

        /// <summary>Stereo.</summary>
        Stereo = 3,

        /// <summary>Multi-channel.</summary>
        MultiChannel = 6,

        /// <summary>Stereo core + multi-channel extension.</summary>
        Combo = 12,
    }
}
