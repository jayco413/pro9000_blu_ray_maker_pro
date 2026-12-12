using BluRayMakerPro9000.Authoring.Binary;

namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>
    /// Splits an AC-3 elementary stream into sync frames (ATSC A/52 section 5.4.1). Only 48 kHz AC-3 (bsid &lt;= 8)
    /// is accepted: BD primary audio is 48 kHz and E-AC-3 needs a different coding type.
    /// </summary>
    public static class Ac3FrameReader
    {
        // Words per frame at 48 kHz indexed by frmsizecod (A/52 Table 5.18).
        private static readonly int[] WordsPerFrame48K =
        [
            64, 64, 80, 80, 96, 96, 112, 112, 128, 128, 160, 160, 192, 192, 224, 224, 256, 256, 320, 320, 384, 384,
            448, 448, 512, 512, 640, 640, 768, 768, 896, 896, 1024, 1024, 1152, 1152, 1280, 1280,
        ];

        /// <summary>Returns every frame of <paramref name="stream"/>.</summary>
        /// <exception cref="InvalidDataException">A frame is malformed, not 48 kHz, or not plain AC-3.</exception>
        public static IReadOnlyList<Ac3Frame> Split(byte[] stream)
        {
            ArgumentNullException.ThrowIfNull(stream);
            List<Ac3Frame> frames = [];
            int offset = 0;
            while (offset < stream.Length)
            {
                if (offset + 8 > stream.Length || stream[offset] != 0x0B || stream[offset + 1] != 0x77)
                {
                    throw new InvalidDataException($"No AC-3 sync word at byte {offset}.");
                }

                BitReader reader = new(stream[(offset + 4)..(offset + 8)]);
                int fscod = (int)reader.Read(2);
                int frmsizecod = (int)reader.Read(6);
                int bsid = (int)reader.Read(5);
                int bsmod = (int)reader.Read(3);
                int acmod = (int)reader.Read(3);
                if (fscod != 0 || frmsizecod >= WordsPerFrame48K.Length)
                {
                    throw new InvalidDataException($"AC-3 frame at byte {offset} is not 48 kHz or has an invalid size code.");
                }

                if (bsid > 8)
                {
                    throw new InvalidDataException($"Stream at byte {offset} is not plain AC-3 (bsid {bsid}).");
                }

                // lfeon follows optional cmixlev/surmixlev/dsurmod fields that depend on acmod (A/52 5.4.2).
                if ((acmod & 1) != 0 && acmod != 1)
                {
                    reader.Skip(2);
                }

                if ((acmod & 4) != 0)
                {
                    reader.Skip(2);
                }

                if (acmod == 2)
                {
                    reader.Skip(2);
                }

                bool lfeOn = reader.ReadFlag();
                int length = WordsPerFrame48K[frmsizecod] * 2;
                if (offset + length > stream.Length)
                {
                    throw new InvalidDataException($"AC-3 frame at byte {offset} is truncated.");
                }

                frames.Add(new Ac3Frame(offset, length, frmsizecod >> 1, bsid, bsmod, acmod, lfeOn));
                offset += length;
            }

            return frames;
        }
    }
}
