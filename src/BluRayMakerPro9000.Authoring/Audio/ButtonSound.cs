namespace BluRayMakerPro9000.Authoring.Audio
{
    /// <summary>
    /// One button sound for sound.bdmv: 48 kHz 16-bit signed LPCM, mono or stereo (the only formats libbluray's
    /// <c>sound_parse.c</c> understands; audio-encoding.md section 2).
    /// </summary>
    /// <param name="Channels">1 (mono) or 2 (stereo).</param>
    /// <param name="Samples">Samples, interleaved L/R for stereo.</param>
    public sealed record ButtonSound(int Channels, IReadOnlyList<short> Samples)
    {
        /// <summary>The only sampling rate the format allows.</summary>
        public const int SampleRate = 48000;

        /// <summary>Gets the duration in seconds.</summary>
        public double DurationSeconds => Samples.Count / (double)Channels / SampleRate;
    }
}
