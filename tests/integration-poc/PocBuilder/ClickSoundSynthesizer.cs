using BluRayMakerPro9000.Authoring.Audio;

namespace BluRayMakerPro9000.IntegrationPoc
{
    /// <summary>Synthesizes the two PoC button sounds deterministically (48 kHz 16-bit LPCM).</summary>
    public static class ClickSoundSynthesizer
    {
        /// <summary>Sound 0, played on selection: a 50 ms mono 1.8 kHz tick.</summary>
        public static ButtonSound SelectTick()
        {
            int frames = ButtonSound.SampleRate * 50 / 1000;
            short[] samples = new short[frames];
            for (int i = 0; i < frames; i++)
            {
                double t = i / (double)ButtonSound.SampleRate;
                samples[i] = (short)(0.25 * short.MaxValue * Math.Sin(2 * Math.PI * 1800 * t) * Math.Exp(-t * 60));
            }

            return new ButtonSound(1, samples);
        }

        /// <summary>Sound 1, played on activation: a 140 ms stereo two-tone confirm (900 Hz then 1350 Hz).</summary>
        public static ButtonSound ActivateConfirm()
        {
            int frames = ButtonSound.SampleRate * 140 / 1000;
            short[] samples = new short[frames * 2];
            for (int i = 0; i < frames; i++)
            {
                double t = i / (double)ButtonSound.SampleRate;
                double frequency = t < 0.06 ? 900 : 1350;
                double envelope = Math.Min(1.0, t / 0.005) * Math.Exp(-(t % 0.07) * 25);
                short value = (short)(0.3 * short.MaxValue * Math.Sin(2 * Math.PI * frequency * t) * envelope);
                samples[2 * i] = value;
                samples[(2 * i) + 1] = value;
            }

            return new ButtonSound(2, samples);
        }
    }
}
