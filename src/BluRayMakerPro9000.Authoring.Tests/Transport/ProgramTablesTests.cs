using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;
using BluRayMakerPro9000.Authoring.Transport;

namespace BluRayMakerPro9000.Authoring.Tests.Transport
{
    public sealed class ProgramTablesTests
    {
        // First three packets of tsMuxeR 2.7.0's title 1 m2ts (TS part, sync byte to the end of the section; 0xFF follows).
        private const string TsMuxerPat = "474000100000b0110000c10000 0000e01f 0001e100 235aab82";
        private const string TsMuxerPmt =
            "474100100002b0390001c10000f001f00c050448444d56 88040ffffcfc 1bf011f00a050848444d56ff1b443f"
            + "81f100f00c050441432d3381040828 0400 77ec34fe";
        private const string TsMuxerSit = "47401f10007ff019ffffc10000f00a6308c1d4c0ffffffffff0001800003 00386d";

        [Fact]
        public void PatPmtAndSitMatchTsMuxer()
        {
            ContinuityCounters counters = new();
            Ac3Frame stereo192 = new(0, 768, BitRateCode: 10, Bsid: 8, Bsmod: 0, Acmod: 2, LfeOn: false);
            byte[] pmt = ProgramTables.Pmt(
            [
                new PmtStream(0x1B, 0x1011, ProgramTables.HdmvVideoDescriptor(VideoFormat.Format1080i, FrameRate.Rate2997, AspectRatio.Ratio16By9)),
                new PmtStream(0x81, 0x1100, ProgramTables.Ac3Descriptors(stereo192)),
            ]);

            AssertPacket(TsMuxerPat, TsPacketBuilder.PsiPacket(HdmvPids.Pat, ProgramTables.Pat(), counters));
            AssertPacket(TsMuxerPmt, TsPacketBuilder.PsiPacket(HdmvPids.Pmt, pmt, counters));
            AssertPacket(TsMuxerSit, TsPacketBuilder.PsiPacket(HdmvPids.Sit, ProgramTables.Sit(), counters));
        }

        [Fact]
        public void PcrPacketMatchesTsMuxerLayout()
        {
            // tsMuxeR: ATS 0x04CA63A0 with PCR base 0x0337_49B8, extension 0 -> "47 10 01 20 b7 10 01 9b a4 dc 7e 00".
            long clock = 0x033749B8L * 300;
            byte[] packet = TsPacketBuilder.Pcr(HdmvPids.Pcr, clock, new ContinuityCounters());
            Assert.Equal("47100120b710019ba4dc7e00", Hex.Format(packet.AsSpan(0, 12)));
            Assert.All(packet.Skip(12), b => Assert.Equal(0xFF, b));
            Assert.Equal(0x04CA63A0, clock & 0x3FFFFFFF);
        }

        private static void AssertPacket(string expectedPrefix, byte[] packet)
        {
            byte[] expected = Hex.Parse(expectedPrefix);
            Assert.Equal(188, packet.Length);
            Assert.Equal(Hex.Format(expected), Hex.Format(packet.AsSpan(0, expected.Length)));
            Assert.All(packet.Skip(expected.Length), b => Assert.Equal(0xFF, b));
        }
    }
}
