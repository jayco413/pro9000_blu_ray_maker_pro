using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Bdmv
{
    public sealed class MplsWriterTests
    {
        [Fact]
        public void ReproducesTheTsMuxerPlaylistByteForByte()
        {
            StreamNumberTable stn = new(
                [new StreamEntry(0x1011, StreamAttributes.H264Video(VideoFormat.Format1080i, FrameRate.Rate2997))],
                [new StreamEntry(0x1100, StreamAttributes.Audio(StreamCodingType.Ac3, AudioPresentationType.Stereo, SamplingFrequency.Khz48, "eng"))],
                [],
                []);
            Playlist playlist = new(
                [new PlayItem("00000", 0x019BFCC0, 0x01B7752A, stn)],
                [
                    new PlaylistMark(MarkType.Entry, 0, 0x019BFCC0),
                    new PlaylistMark(MarkType.Entry, 0, 0x01A2DC52),
                    new PlaylistMark(MarkType.Entry, 0, 0x01A9BBE4),
                    new PlaylistMark(MarkType.Entry, 0, 0x01B09B76),
                ]);

            Assert.Equal(TsMuxerFixtures.Playlist, Hex.Format(MplsWriter.Write(playlist)));
        }

        [Fact]
        public void WritesTheMenuStnExampleFromTheResearch()
        {
            // bdmv-file-formats.md section 3.5: 1 video, 1 LPCM stereo audio, 1 IG; STN length 62.
            StreamNumberTable stn = new(
                [new StreamEntry(0x1011, StreamAttributes.H264Video(VideoFormat.Format1080p, FrameRate.Rate23976))],
                [new StreamEntry(0x1100, StreamAttributes.Audio(StreamCodingType.Lpcm, AudioPresentationType.Stereo, SamplingFrequency.Khz48, "eng"))],
                [],
                [new StreamEntry(0x1400, StreamAttributes.InteractiveGraphics("eng"))]);
            UoMask menuMask = UoMask.None.Prohibit(UserOperation.ChapterSearch, UserOperation.TimeSearch,
                UserOperation.SkipToNextPoint, UserOperation.SkipBackToPreviousPoint);
            Playlist playlist = new(
                [new PlayItem("00001", 1000, 2000, stn, UoMask: menuMask, Still: StillMode.Infinite)],
                [new PlaylistMark(MarkType.Entry, 0, 1000)]);

            byte[] bytes = MplsWriter.Write(playlist);

            string expectedStn = "003e 0000 0101 0001 0000 0000 00000000"
                + "0901 1011 000000000000 05 1b 61 000000"
                + "0901 1100 000000000000 05 80 31 656e67"
                + "0901 1400 000000000000 05 91 656e67 00";
            Assert.Contains(Hex.Format(Hex.Parse(expectedStn)), Hex.Format(bytes));
            int playItem = 0x3A + 10;
            Assert.Equal(0x3C, bytes[playItem + 2 + 5 + 4 + 2 + 1 + 4 + 4]); // byte 0 of the PlayItem UO mask
            Assert.Equal(2, bytes[playItem + 2 + 5 + 4 + 2 + 1 + 4 + 4 + 8 + 1]); // still_mode infinite
        }

        [Fact]
        public void RejectsMarksOutsideTheirPlayItem()
        {
            StreamNumberTable stn = new([new StreamEntry(0x1011, StreamAttributes.H264Video(VideoFormat.Format1080p, FrameRate.Rate24))], [], [], []);
            Playlist playlist = new([new PlayItem("00001", 1000, 2000, stn)], [new PlaylistMark(MarkType.Entry, 0, 3000)]);
            Assert.Throws<ArgumentException>(() => MplsWriter.Write(playlist));
        }
    }
}
