using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Graphics
{
    public sealed class IgDisplaySetEncoderTests
    {
        [Fact]
        public void TimestampsFollowTheDecoderModelOrdering()
        {
            IReadOnlyList<GraphicsSegment> segments = IgDisplaySetEncoder.Encode(SyntheticStreams.Menu(), 54_000_000, IgDecoderModel.Conservative);

            GraphicsSegment ics = segments[0];
            List<GraphicsSegment> objects = segments.Where(s => s.Bytes[0] == 0x15).ToList();
            GraphicsSegment end = segments[^1];

            Assert.Equal(0x18, ics.Bytes[0]);
            Assert.True(ics.Dts <= objects[0].Dts);
            for (int i = 1; i < objects.Count; i++)
            {
                Assert.Equal(objects[i - 1].Pts, objects[i].Dts); // DTS(ODS i) = PTS(ODS i-1)
            }

            Assert.Equal(objects[^1].Pts, end.Pts);
            Assert.True(ics.Pts - objects[^1].Pts >= IgDecoderModel.Conservative.PlaneCompositionTicks(1920, 1080));
            Assert.All(segments, s => Assert.True(54_000_000 - s.Dts <= IgDecoderModel.MaxDecodeLeadTicks));
        }

        [Fact]
        public void RejectsDisplaySetsThatOverflowTheObjectBuffer()
        {
            IgDisplaySet menu = SyntheticStreams.Menu();
            IndexedImage huge = new(1920, 1080, new byte[1920 * 1080]);
            IgDisplaySet tooBig = menu with { Objects = [new IgObject(0, huge), new IgObject(1, huge), new IgObject(2, huge)] };

            Assert.Throws<ArgumentException>(() => IgDisplaySetEncoder.Encode(tooBig, 54_000_000, IgDecoderModel.Conservative));
        }
    }
}
