using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Graphics
{
    public sealed class RleEncoderTests
    {
        [Fact]
        public void UsesTheShortestCodeForEachRunAndEndsEveryLine()
        {
            // Row: 1 x colour 5, 2 x colour 6, 3 x colour 7, 1 x colour 0, 64 x colour 0, 70 x colour 9.
            List<byte> row = [5, 6, 6, 7, 7, 7, 0];
            row.AddRange(Enumerable.Repeat((byte)0, 64));
            row.AddRange(Enumerable.Repeat((byte)9, 70));
            IndexedImage image = new(row.Count, 1, [.. row]);

            byte[] rle = RleEncoder.Encode(image);

            // 05 | 06 06 | 00 83 07 | 00 41 (65 zeros: 1 + 64 merge) ... colour 0 run is 65 -> 00 40 41
            Assert.Equal("05" + "0606" + "008307" + "004041" + "00c04609" + "0000", Hex.Format(rle));
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(63, 2)]
        [InlineData(64, 3)]
        [InlineData(4096, 5)]
        [InlineData(520, 80)]
        public void RoundTripsThroughTheLibblurayDecoder(int width, int height)
        {
            byte[] pixels = new byte[width * height];
            uint state = 12345;
            for (int i = 0; i < pixels.Length; i++)
            {
                state = (state * 1103515245) + 12345;
                int r = (int)(state >> 16) % 10;
                pixels[i] = r < 6 ? (byte)0xFF : r < 8 ? (byte)0 : (byte)(r * 7);
                if (i > 0 && r % 3 == 0)
                {
                    pixels[i] = pixels[i - 1]; // build runs
                }
            }

            byte[] rle = RleEncoder.Encode(new IndexedImage(width, height, pixels));

            Assert.Equal(pixels, LibblurayRleDecoder.Decode(rle, width, height));
            Assert.Equal(height, CountEndOfLines(rle));
        }

        private static int CountEndOfLines(byte[] rle)
        {
            // Walk codes the way the decoder does and count the 00 00 markers.
            int count = 0;
            int i = 0;
            while (i < rle.Length)
            {
                if (rle[i] != 0)
                {
                    i++;
                    continue;
                }

                byte flags = rle[i + 1];
                if (flags == 0)
                {
                    count++;
                    i += 2;
                }
                else
                {
                    i += 2 + ((flags & 0x40) != 0 ? 1 : 0) + ((flags & 0x80) != 0 ? 1 : 0);
                }
            }

            return count;
        }
    }
}
