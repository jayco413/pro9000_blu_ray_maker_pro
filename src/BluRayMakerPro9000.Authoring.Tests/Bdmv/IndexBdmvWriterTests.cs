using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Bdmv
{
    public sealed class IndexBdmvWriterTests
    {
        // tsMuxeR 2.7.0 output (identical to its blurayHelper.cpp template; bdmv-file-formats.md section 1.5).
        private const string TsMuxerIndex = TsMuxerFixtures.Index;

        [Fact]
        public void ReproducesTheTsMuxerIndexByteForByte()
        {
            IndexTable table = new(
                new IndexEntry(2, HdmvPlaybackType.Interactive),
                new IndexEntry(1, HdmvPlaybackType.Interactive),
                [new IndexEntry(0, HdmvPlaybackType.Movie)]);

            byte[] bytes = IndexBdmvWriter.Write(table);

            Assert.Equal(120, bytes.Length);
            Assert.Equal(TsMuxerIndex, Hex.Format(bytes));
        }

        [Fact]
        public void WritesAccessTypeOnlyForTitles()
        {
            IndexTable table = new(
                IndexEntry.Absent,
                new IndexEntry(1, HdmvPlaybackType.Interactive, TitleAccess.Hidden),
                [new IndexEntry(5, HdmvPlaybackType.Movie, TitleAccess.JumpProhibited | TitleAccess.Hidden)]);

            byte[] bytes = IndexBdmvWriter.Write(table);

            Assert.Equal("400000004000ffff00000000", Hex.Format(bytes.AsSpan(0x52, 12)));
            Assert.Equal(0x40, bytes[0x5E]); // TopMenu: access bits are not written
            Assert.Equal(0x70, bytes[0x6C]); // Title: HDMV + access 3
            Assert.Equal(0x0005, (bytes[0x72] << 8) | bytes[0x73]);
            Assert.Equal(0xFFFF, (bytes[0x58] << 8) | bytes[0x59]);
        }
    }
}
