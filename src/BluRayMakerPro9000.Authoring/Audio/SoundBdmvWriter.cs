using BluRayMakerPro9000.Authoring.Binary;
using BluRayMakerPro9000.Authoring.Bdmv;

namespace BluRayMakerPro9000.Authoring.Audio
{
    /// <summary>
    /// Writes BDMV/AUXDATA/sound.bdmv (BCLK), the button sound table referenced by IG selected/activated sound ids.
    /// </summary>
    /// <remarks>
    /// Layout from the only public reader, libbluray <c>bdnav/sound_parse.c</c> (bdmv-file-formats.md section 5):
    /// header, index at byte 40 (length = 2 + 10 x n, at least one entry), then the sample data at
    /// SoundData_start_address, which we place on a 4-byte boundary with offsets packed contiguously from 0.
    /// Samples are 16-bit big-endian. Sound ids are the 0-based list positions; 0xFF in a button means "none".
    /// </remarks>
    public static class SoundBdmvWriter
    {
        private const int IndexOffset = 40;

        // A commonly quoted total limit for button sounds is 2 MB (UNVERIFIED, bdmv-file-formats.md section 5).
        private const int RecommendedMaximumBytes = 2 * 1024 * 1024;

        /// <summary>Serializes <paramref name="sounds"/> (1..255 entries).</summary>
        /// <exception cref="ArgumentException">No sounds, too many, a bad channel count, or more than 2 MB of samples.</exception>
        public static byte[] Write(IReadOnlyList<ButtonSound> sounds)
        {
            ArgumentNullException.ThrowIfNull(sounds);
            if (sounds.Count is < 1 or > 254)
            {
                throw new ArgumentException("sound.bdmv needs 1..254 sounds (0xFF is the 'no sound' id).", nameof(sounds));
            }

            long totalBytes = sounds.Sum(s => s.Samples.Count * 2L);
            if (totalBytes > RecommendedMaximumBytes)
            {
                throw new ArgumentException(
                    $"Button sounds total {totalBytes} bytes; keep them under {RecommendedMaximumBytes} bytes.", nameof(sounds));
            }

            int indexEnd = IndexOffset + 4 + 2 + (10 * sounds.Count);
            int dataStart = (indexEnd + 3) & ~3;

            BitWriter writer = new();
            writer.WriteAscii("BCLK", 4);
            writer.WriteAscii(BdmvFormat.Version, 4);
            writer.Write((uint)dataStart, 32);
            writer.Write(0, 32); // ExtensionData_start_address
            writer.PadTo(IndexOffset);

            writer.Write((uint)(2 + (10 * sounds.Count)), 32);
            writer.WriteZeros(8);
            writer.Write((uint)sounds.Count, 8);
            uint offset = 0;
            foreach (ButtonSound sound in sounds)
            {
                if (sound.Channels is not (1 or 2) || sound.Samples.Count % sound.Channels != 0 || sound.Samples.Count == 0)
                {
                    throw new ArgumentException("Each sound must be non-empty mono or stereo with whole frames.", nameof(sounds));
                }

                writer.Write(sound.Channels == 1 ? 1u : 3u, 4); // channel_configuration
                writer.Write(1, 4);                              // sampling_frequency: 48 kHz
                writer.Write(1, 2);                              // bits_per_sample: 16
                writer.WriteZeros(6);
                writer.Write(offset, 32);
                uint length = (uint)(sound.Samples.Count * 2);
                writer.Write(length, 32);
                offset += length;
            }

            writer.PadTo(dataStart);
            foreach (ButtonSound sound in sounds)
            {
                foreach (short sample in sound.Samples)
                {
                    writer.Write((ushort)sample, 16);
                }
            }

            return writer.ToArray();
        }
    }
}
