using BluRayMakerPro9000.Authoring.Graphics;

namespace BluRayMakerPro9000.Authoring.Tests.Graphics
{
    public sealed class PaletteQuantizerTests
    {
        [Fact]
        public void ConvertsWithLimitedRangeBt709()
        {
            Assert.Equal(new PaletteEntry(235, 128, 128, 255), ColorSpace.ToPaletteEntry(255, 255, 255, 255, hd: true));
            Assert.Equal(new PaletteEntry(16, 128, 128, 255), ColorSpace.ToPaletteEntry(0, 0, 0, 255, hd: true));
            // BT.709 red: Y = 16 + 219 * 0.2126 = 62.6, Cr = 240 (clamped), Cb = 128 - 224 * 0.2126 / 1.8556 = 102.3
            Assert.Equal(new PaletteEntry(63, 240, 102, 128), ColorSpace.ToPaletteEntry(255, 0, 0, 128, hd: true));
            Assert.Equal(new PaletteEntry(81, 240, 90, 255), ColorSpace.ToPaletteEntry(255, 0, 0, 255, hd: false));
        }

        [Fact]
        public void KeepsFewColoursExactAndMapsTransparencyTo0xFF()
        {
            RgbaImage image = new(2, 2, [255, 0, 0, 255, 0, 0, 0, 0, 0, 255, 0, 128, 255, 0, 0, 255]);

            QuantizedGraphics result = PaletteQuantizer.Quantize([image], 3, hd: true);

            Assert.True(result.IsExact);
            Assert.Equal(3, result.Palette.Id);
            Assert.Equal(Palette.TransparentIndex, result.Images[0].Indices[1]);
            Assert.Equal(result.Images[0].Indices[0], result.Images[0].Indices[3]);
            Assert.NotEqual(result.Images[0].Indices[0], result.Images[0].Indices[2]);
            Assert.Equal(0, result.Palette.Entries[Palette.TransparentIndex].T);
            Assert.Equal(3, result.Palette.Entries.Count);
        }

        [Fact]
        public void ReducesManyColoursTo255DeterministicallyWithSmallError()
        {
            // 64 x 64 gradient with 4096 distinct opaque colours.
            byte[] pixels = new byte[64 * 64 * 4];
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int i = ((y * 64) + x) * 4;
                    pixels[i] = (byte)(x * 4);
                    pixels[i + 1] = (byte)(y * 4);
                    pixels[i + 2] = (byte)((x + y) * 2);
                    pixels[i + 3] = 255;
                }
            }

            RgbaImage image = new(64, 64, pixels);
            QuantizedGraphics first = PaletteQuantizer.Quantize([image], 0, hd: true);
            QuantizedGraphics second = PaletteQuantizer.Quantize([image], 0, hd: true);

            Assert.False(first.IsExact);
            Assert.True(first.Palette.Entries.Count <= 256);
            Assert.DoesNotContain(first.Images[0].Indices, i => i == Palette.TransparentIndex);
            Assert.Equal(first.Images[0].Indices, second.Images[0].Indices);

            // Mean luma error after the round trip stays small (a 255-colour median cut of a smooth gradient).
            double error = 0;
            for (int p = 0; p < 64 * 64; p++)
            {
                PaletteEntry expected = ColorSpace.ToPaletteEntry(pixels[p * 4], pixels[(p * 4) + 1], pixels[(p * 4) + 2], 255, true);
                PaletteEntry actual = first.Palette.Entries[first.Images[0].Indices[p]];
                error += Math.Abs(expected.Y - actual.Y);
            }

            Assert.True(error / (64 * 64) < 4.0, $"mean luma error {error / (64 * 64)}");
        }
    }
}
