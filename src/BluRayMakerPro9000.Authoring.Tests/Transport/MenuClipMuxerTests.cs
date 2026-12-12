using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;
using BluRayMakerPro9000.Authoring.Transport;

namespace BluRayMakerPro9000.Authoring.Tests.Transport
{
    public sealed class MenuClipMuxerTests
    {
        private static MenuClipSource Source(byte[]? video = null) => new(
            video ?? SyntheticStreams.H264(frames: 90, gop: 30),
            VideoFormat.Format1080i,
            FrameRate.Rate2997,
            SyntheticStreams.Ac3(frames: 94),
            "eng",
            SyntheticStreams.Menu(),
            "eng");

        [Fact]
        public void ProducesAnAlignedBdavStreamStartingWithPsi()
        {
            MuxedClip clip = MenuClipMuxer.Mux(Source());

            Assert.Equal(0, clip.M2ts.Length % 6144);
            Assert.Equal((uint)(clip.M2ts.Length / 192), clip.ClipInfo.SourcePacketCount);
            int[] firstPids = Enumerable.Range(0, 4).Select(i => Pid(clip.M2ts, i)).ToArray();
            Assert.Equal(new[] { 0x0000, 0x0100, 0x001F, 0x1001 }, firstPids);
            for (int spn = 0; spn < clip.M2ts.Length / 192; spn++)
            {
                Assert.Equal(0x47, clip.M2ts[(spn * 192) + 4]);
                Assert.Equal(0, clip.M2ts[spn * 192] & 0xC0); // copy_permission_indicator 00
            }
        }

        [Fact]
        public void IgSegmentsSurviveLibblurayStyleDemuxInOrderWithTheirTimestamps()
        {
            MenuClipSource source = Source();
            MuxedClip clip = MenuClipMuxer.Mux(source);
            IReadOnlyList<GraphicsSegment> expected = IgDisplaySetEncoder.Encode(source.Menu, 54_000_000, IgDecoderModel.Conservative);

            List<M2tsDemuxer.Pes> pes = M2tsDemuxer.Demux(clip.M2ts, HdmvPids.FirstInteractiveGraphics);

            Assert.Equal(expected.Count, pes.Count);
            for (int i = 0; i < pes.Count; i++)
            {
                Assert.Equal(expected[i].Bytes, pes[i].Payload);
                Assert.Equal(expected[i].Pts, pes[i].Pts);
                Assert.Equal(expected[i].Dts, pes[i].Dts ?? pes[i].Pts); // PTS-only PES when DTS == PTS
                Assert.Equal(expected[i].Dts == expected[i].Pts, pes[i].Dts is null);
            }

            Assert.Equal(0x18, pes[0].Payload[0]);
            Assert.Equal(0x80, pes[^1].Payload[0]);
            Assert.Equal(54_000_000, pes[0].Pts);
            Assert.True(clip.MinimumDeadlineMarginTicks >= 900);
        }

        [Fact]
        public void EpMapPointsAtTheIdrPesPackets()
        {
            MuxedClip clip = MenuClipMuxer.Mux(Source());
            List<M2tsDemuxer.Pes> audio = M2tsDemuxer.Demux(clip.M2ts, HdmvPids.FirstAudio);

            Assert.Equal(3, clip.ClipInfo.EpMap.Count);
            Assert.Equal(94, audio.Count);
            foreach (EpMapEntry entry in clip.ClipInfo.EpMap)
            {
                int offset = (int)entry.Spn * 192;
                Assert.Equal(HdmvPids.Video, Pid(clip.M2ts, (int)entry.Spn));
                Assert.Equal(0x40, clip.M2ts[offset + 5] & 0x40); // PES starts here
                Assert.Equal(new byte[] { 0, 0, 1, 0xE0 }, clip.M2ts.AsSpan(offset + 8, 4).ToArray());
            }

            Assert.Equal(new ulong[] { 54_000_000, 54_000_000 + (30 * 3003), 54_000_000 + (60 * 3003) }, clip.ClipInfo.EpMap.Select(e => e.Pts));
            Assert.Equal(27_000_000u, clip.ClipInfo.PresentationStart);
            Assert.Equal((uint)((54_000_000 + (90 * 3003)) / 2), clip.ClipInfo.PresentationEnd);
            Assert.Equal(3, clip.ClipInfo.Streams.Count);
            Assert.Single(clip.Streams.InteractiveGraphics);
        }

        [Fact]
        public void PcrRepeatsWithin100MillisecondsAndAtsMatchesPcr()
        {
            MuxedClip clip = MenuClipMuxer.Mux(Source());
            long? previous = null;
            for (int spn = 0; spn < clip.M2ts.Length / 192; spn++)
            {
                if (Pid(clip.M2ts, spn) != HdmvPids.Pcr)
                {
                    continue;
                }

                int p = (spn * 192) + 4;
                long pcrBase = ((long)clip.M2ts[p + 6] << 25) | ((long)clip.M2ts[p + 7] << 17) | ((long)clip.M2ts[p + 8] << 9)
                    | ((long)clip.M2ts[p + 9] << 1) | ((long)clip.M2ts[p + 10] >> 7);
                long pcr = (pcrBase * 300) + (((clip.M2ts[p + 10] & 1) << 8) | clip.M2ts[p + 11]);
                long ats = ((long)(clip.M2ts[spn * 192] & 0x3F) << 24) | ((long)clip.M2ts[(spn * 192) + 1] << 16) | ((long)clip.M2ts[(spn * 192) + 2] << 8) | clip.M2ts[(spn * 192) + 3];
                Assert.Equal(pcr & 0x3FFFFFFF, ats);
                if (previous is long last)
                {
                    Assert.True(pcr - last <= 27_000_000 / 10, $"PCR gap {(pcr - last) / 27000.0} ms");
                }

                previous = pcr;
            }

            Assert.NotNull(previous);
        }

        [Fact]
        public void RejectsBFramesAndStreamsWithoutAud()
        {
            Assert.Throws<InvalidDataException>(() => MenuClipMuxer.Mux(Source(SyntheticStreams.H264(30, 10, withBFrame: true))));
            Assert.Throws<InvalidDataException>(() => MenuClipMuxer.Mux(Source([0, 0, 0, 1, 0x67, 0x64])));
        }

        [Fact]
        public void IsDeterministic()
        {
            Assert.Equal(MenuClipMuxer.Mux(Source()).M2ts, MenuClipMuxer.Mux(Source()).M2ts);
        }

        private static int Pid(byte[] m2ts, int spn) => ((m2ts[(spn * 192) + 5] & 0x1F) << 8) | m2ts[(spn * 192) + 6];
    }
}
