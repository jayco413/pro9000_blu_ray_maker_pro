using BluRayMakerPro9000.Authoring.Audio;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Audio
{
    public sealed class SoundBdmvWriterTests
    {
        [Fact]
        public void WritesHeaderIndexAndBigEndianSamples()
        {
            ButtonSound mono = new(1, [1, -1, 0x1234]);
            ButtonSound stereo = new(2, [100, -100, 200, -200]);

            byte[] bytes = SoundBdmvWriter.Write([mono, stereo]);

            // Index: 40 + 4 + 2 + 2 x 10 = 66 -> data starts at 68.
            Assert.Equal("BCLK0200", System.Text.Encoding.ASCII.GetString(bytes, 0, 8));
            Assert.Equal("00000044" + "00000000", Hex.Format(bytes.AsSpan(8, 8)));
            Assert.Equal("00000016" + "00" + "02", Hex.Format(bytes.AsSpan(40, 6)));
            Assert.Equal("1140" + "00000000" + "00000006", Hex.Format(bytes.AsSpan(46, 10)));
            Assert.Equal("3140" + "00000006" + "00000008", Hex.Format(bytes.AsSpan(56, 10)));
            Assert.Equal("0001ffff1234" + "0064ff9c00c8ff38", Hex.Format(bytes.AsSpan(68)));
        }

        [Fact]
        public void RejectsEmptyOrInvalidSounds()
        {
            Assert.Throws<ArgumentException>(() => SoundBdmvWriter.Write([]));
            Assert.Throws<ArgumentException>(() => SoundBdmvWriter.Write([new ButtonSound(2, [1, 2, 3])]));
            Assert.Throws<ArgumentException>(() => SoundBdmvWriter.Write([new ButtonSound(6, [1, 2, 3, 4, 5, 6])]));
        }
    }
}
