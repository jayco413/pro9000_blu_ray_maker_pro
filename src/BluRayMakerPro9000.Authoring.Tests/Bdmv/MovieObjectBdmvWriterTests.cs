using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Bdmv
{
    public sealed class MovieObjectBdmvWriterTests
    {
        // MovieObject.bdmv written by tsMuxeR 2.7.0 for a one-title disc (decoded in hdmv-navigation.md 5.3).
        private const string TsMuxerMovieObjects = TsMuxerFixtures.MovieObjects;

        [Fact]
        public void ReproducesTheTsMuxerMovieObjectsByteForByte()
        {
            HdmvOperand r(int n) => HdmvOperand.Gpr(n);
            HdmvOperand imm(uint v) => HdmvOperand.Immediate(v);
            MovieObject title = new(true, false, false,
            [
                HdmvCommands.Move(r(10), r(0)),
                HdmvCommands.Move(0, 0),
                HdmvCommands.Move(0, 0),
                HdmvCommands.PlayPlaylistAtMark(imm(0), r(10)),
                HdmvCommands.Break(),
            ]);
            MovieObject topMenu = new(true, false, false,
            [
                HdmvCommands.Move(r(10), r(3)),
                HdmvCommands.Move(3, 0xFFFF),
                HdmvCommands.NotEqual(r(10), imm(0xFFFF)),
                HdmvCommands.PlayPlaylist(r(10)),
                HdmvCommands.Move(r(10), r(4)),
                HdmvCommands.Move(4, 0),
                HdmvCommands.NotEqual(r(10), imm(0)),
                HdmvCommands.JumpTitle(r(10)),
                HdmvCommands.JumpTitle(1),
            ]);
            MovieObject firstPlay = new(true, false, false,
            [
                HdmvCommands.Move(0, 0),
                HdmvCommands.Move(2, 1),
                HdmvCommands.Move(3, 0xFFFF),
                HdmvCommands.Move(4, 0),
                HdmvCommands.JumpTitle(0),
            ]);

            byte[] bytes = MovieObjectBdmvWriter.Write([title, topMenu, firstPlay]);

            Assert.Equal(290, bytes.Length);
            Assert.Equal(TsMuxerMovieObjects, Hex.Format(bytes));
        }

        [Fact]
        public void WritesObjectFlags()
        {
            byte[] bytes = MovieObjectBdmvWriter.Write([new MovieObject(false, true, true, [HdmvCommands.Nop()])]);
            Assert.Equal(0x60, bytes[50]);
            Assert.Equal(50 + 4 + 12, bytes.Length);
            Assert.Equal((uint)(bytes.Length - 44), (uint)((bytes[40] << 24) | (bytes[41] << 16) | (bytes[42] << 8) | bytes[43]));
        }
    }
}
