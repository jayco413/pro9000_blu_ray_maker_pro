using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Bdmv
{
    public sealed class ClipInfoTests
    {
        [Fact]
        public void ReadsTheTsMuxerClip()
        {
            ClipInfo clip = ClipInfoReader.Read(Hex.Parse(TsMuxerFixtures.ClipInfo));

            Assert.Equal(225568u, clip.SourcePacketCount);
            Assert.Equal(27000000u, clip.PresentationStart);
            Assert.Equal(28800298u, clip.PresentationEnd);
            Assert.Equal(6_000_000u, clip.TsRecordingRate);
            Assert.Equal(2, clip.Streams.Count);
            Assert.Equal(StreamAttributes.H264Video(VideoFormat.Format1080i, FrameRate.Rate2997, AspectRatio.Ratio16By9), clip.Streams[0].Attributes);
            Assert.Equal((ushort)0x1100, clip.Streams[1].Pid);
            Assert.Equal("eng", clip.Streams[1].Attributes.Language);
            Assert.Equal(40, clip.EpMap.Count);
            Assert.Equal(4u, clip.EpMap[0].Spn);
            Assert.Equal(54_000_000UL >> 9, clip.EpMap[0].Pts >> 9);
        }

        [Fact]
        public void WriterReproducesTheTsMuxerClipFromItsParsedContent()
        {
            // Round trip: every byte tsMuxeR wrote (layout, padding, ISRC, EP coarse/fine split) comes back.
            byte[] original = Hex.Parse(TsMuxerFixtures.ClipInfo);
            byte[] rewritten = ClipInfoWriter.Write(ClipInfoReader.Read(original));
            Assert.Equal(Hex.Format(original), Hex.Format(rewritten));
        }

        [Fact]
        public void IgStreamCodingInfoIs22Bytes()
        {
            ClipInfo clip = new(32, 1000, 2000,
                [new ClipStream(0x1400, StreamAttributes.InteractiveGraphics("eng"))], 0x1011, []);
            ClipInfo back = ClipInfoReader.Read(ClipInfoWriter.Write(clip));
            Assert.Equal(clip.Streams[0], back.Streams[0]);
        }

        [Fact]
        public void CoarseEntriesSplitOnPtsAndSpnBoundaries()
        {
            List<EpMapEntry> entries =
            [
                new(54_000_000, 4, 1),
                new(54_000_000 + 3003 * 30, 0x1FFF0, 2),
                new(54_000_000 + 3003 * 60, 0x20010, 3), // crosses SPN & 0xFFFE0000 -> new coarse entry
                new(54_525_000, 0x20100, 1),             // crosses PTS >> 19 -> new coarse entry
            ];
            ClipInfo clip = new(0x30000, 27_000_000, 28_000_000,
                [new ClipStream(0x1011, StreamAttributes.H264Video(VideoFormat.Format1080i, FrameRate.Rate2997))], 0x1011, entries);

            ClipInfo back = ClipInfoReader.Read(ClipInfoWriter.Write(clip));

            Assert.Equal(entries.Select(e => e.Spn), back.EpMap.Select(e => e.Spn));
            Assert.Equal(entries.Select(e => e.Pts >> 9), back.EpMap.Select(e => e.Pts >> 9));
            Assert.Equal(entries.Select(e => e.EndPositionCode), back.EpMap.Select(e => e.EndPositionCode));
        }
    }
}
