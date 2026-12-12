using BluRayMakerPro9000.Authoring.Tests.TestSupport;
using BluRayMakerPro9000.Authoring.Transport;

namespace BluRayMakerPro9000.Authoring.Tests.Transport
{
    public sealed class ElementaryStreamReaderTests
    {
        [Fact]
        public void SplitsH264AtAccessUnitDelimiters()
        {
            byte[] stream = SyntheticStreams.H264(frames: 7, gop: 3);
            IReadOnlyList<H264AccessUnit> units = H264AccessUnitReader.Split(stream);

            Assert.Equal(7, units.Count);
            Assert.Equal(new[] { true, false, false, true, false, false, true }, units.Select(u => u.IsIdr));
            Assert.All(units.Where(u => u.IsIdr), u => Assert.True(u.HasParameterSets));
            Assert.Equal(stream.Length, units.Sum(u => u.Length));
            Assert.Equal(0, units[0].Offset);
        }

        [Fact]
        public void ParsesAc3Frames()
        {
            IReadOnlyList<Ac3Frame> frames = Ac3FrameReader.Split(SyntheticStreams.Ac3(3));
            Assert.Equal(3, frames.Count);
            Assert.All(frames, f =>
            {
                Assert.Equal(768, f.Length);
                Assert.Equal(10, f.BitRateCode);
                Assert.Equal(2, f.Acmod);
            });
            Assert.Throws<InvalidDataException>(() => Ac3FrameReader.Split([0x0B, 0x77, 0, 0, 0x54, 0x40, 0x40, 0]));
        }
    }
}
