using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Binary;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;
using BluRayMakerPro9000.Authoring.Transport;

namespace BluRayMakerPro9000.Authoring.Tests.Transport
{
    /// <summary>IG injection into a finished clip: untouched original packets, timing, PMT, CLPI and EP map.</summary>
    public sealed class IgClipInjectorTests
    {
        private static IgDisplaySet DisplaySet()
        {
            byte[] pixels = new byte[60 * 20 * 4];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = 237;
                pixels[i + 1] = 230;
                pixels[i + 2] = 214;
                pixels[i + 3] = (byte)(i % 8 == 0 ? 255 : 200);
            }

            return InFilmMenuGraphics.Build(
                new InFilmMenuArtwork(1920, 1080, FrameRate.Rate2997, new RgbaImage(60, 20, pixels), 1700, 60, 4001, 4002),
                NavigationCompiler.ReturnToMenuCommands());
        }

        private static (byte[] Original, ClipInfo Clip, byte[] Output, IgInjectionResult Result) Run(int seconds, IReadOnlyList<uint> marks)
        {
            (byte[] m2ts, ClipInfo clip) = SyntheticClip.Build(seconds);
            using MemoryStream input = new(m2ts, writable: false);
            using MemoryStream output = new();
            IgInjectionResult result = IgClipInjector.Inject(input, output, clip, DisplaySet(), marks);
            return (m2ts, clip, output.ToArray(), result);
        }

        private static uint MarkAt(ClipInfo clip, int second) => (uint)(clip.EpMap[second].Pts / 2);

        [Fact]
        public void PlacesEpochStartPeriodicAndChapterDisplaySets()
        {
            (byte[] m2ts, ClipInfo clip) = SyntheticClip.Build(12);
            uint mark = MarkAt(clip, 8);
            using MemoryStream input = new(m2ts, writable: false);
            using MemoryStream output = new();

            IgInjectionResult result = IgClipInjector.Inject(input, output, clip, DisplaySet(), [(uint)(SyntheticClip.FirstPts / 2), mark]);

            // 12 s at 5 s: periodic 5 s (10 s is within half an interval of the end), chapter at 8 s (3 s from 5 s: kept).
            Assert.Equal(3, result.DisplaySets.Count);
            Assert.Equal(CompositionState.EpochStart, result.DisplaySets[0].State);
            Assert.Equal(SyntheticClip.FirstPts, result.DisplaySets[0].Pts);
            Assert.True(result.DisplaySets[0].FirstSpn > result.ClipInfo.EpMap[0].Spn, "the Epoch Start follows the first EP entry");
            Assert.All(result.DisplaySets.Skip(1), s => Assert.Equal(CompositionState.AcquisitionPoint, s.State));
            IgDisplaySetPlacement chapter = Assert.Single(result.DisplaySets, s => s.AtChapter);
            Assert.True(chapter.Pts >= (long)mark * 2);
            Assert.True(chapter.Pts - ((long)mark * 2) < 45_000, "the chapter display set is presented within half a second of the mark");
            Assert.All(result.DisplaySets, s => Assert.True(s.MarginTicks >= 900));
            Assert.Equal(0, output.Length % 6144);
            Assert.Equal(output.Length / 192, result.OutputPackets);
        }

        [Fact]
        public void ChapterDisplaySetFollowsTheEntryPointInTheNewClip()
        {
            (byte[] _, ClipInfo clip, byte[] output, IgInjectionResult result) = Run(12, [(uint)(SyntheticClip.FirstPts / 2), (uint)(54_720_000 / 2)]);
            IgDisplaySetPlacement chapter = Assert.Single(result.DisplaySets, s => s.AtChapter);
            EpMapEntry entry = result.ClipInfo.EpMap.Single(e => (long)e.Pts == 54_720_000);

            // A chapter jump reads from the entry's SPN: the display set must come after it, and soon.
            Assert.True(chapter.FirstSpn > entry.Spn);
            Assert.True(chapter.FirstSpn - entry.Spn < 200);
            Assert.Equal(0x1400, ((output[(chapter.FirstSpn * 192) + 5] & 0x1F) << 8) | output[(chapter.FirstSpn * 192) + 6]);
            Assert.Equal(clip.EpMap.Count, result.ClipInfo.EpMap.Count);
        }

        [Fact]
        public void VerificationPassesAndEveryOriginalPacketIsKept()
        {
            (byte[] original, ClipInfo clip, byte[] output, IgInjectionResult result) = Run(12, [(uint)(54_720_000 / 2)]);

            IgVerification check = IgClipInjector.Verify(new MemoryStream(original), new MemoryStream(output), clip, result.ClipInfo, result.PmtPayload);

            Assert.True(check.Ok, string.Join(" | ", check.Problems));
            Assert.Equal(result.InputPackets, check.OriginalPackets);
            Assert.Equal(1, check.EpochStarts);
            Assert.Equal(result.DisplaySets.Count - 1, check.AcquisitionPoints);
            Assert.Equal(result.GraphicsPackets, check.GraphicsPackets);
            Assert.True(check.MinimumSpacing >= check.OriginalMinimumSpacing);
            Assert.True(check.MinimumMarginTicks >= 900);
        }

        [Fact]
        public void VerificationCatchesAChangedVideoPacket()
        {
            (byte[] original, ClipInfo clip, byte[] output, IgInjectionResult result) = Run(8, []);
            int spn = (int)result.ClipInfo.EpMap[3].Spn + 1;
            output[(spn * 192) + 100] ^= 0x55;

            IgVerification check = IgClipInjector.Verify(new MemoryStream(original), new MemoryStream(output), clip, result.ClipInfo, result.PmtPayload);

            Assert.False(check.Ok);
            Assert.Contains(check.Problems, p => p.Contains("differs", StringComparison.Ordinal));
        }

        [Fact]
        public void EpMapEntriesStillPointAtTheirPictures()
        {
            (byte[] original, ClipInfo clip, byte[] output, IgInjectionResult result) = Run(10, []);

            for (int i = 0; i < clip.EpMap.Count; i++)
            {
                Assert.Equal(clip.EpMap[i].Pts, result.ClipInfo.EpMap[i].Pts);
                Assert.Equal(
                    original.AsSpan((int)clip.EpMap[i].Spn * 192, 192).ToArray(),
                    output.AsSpan((int)result.ClipInfo.EpMap[i].Spn * 192, 192).ToArray());
            }
        }

        [Fact]
        public void IgSegmentsDemuxWithTheirTimestampsAndStates()
        {
            (byte[] _, ClipInfo _, byte[] output, IgInjectionResult result) = Run(12, []);

            List<M2tsDemuxer.Pes> pes = M2tsDemuxer.Demux(output, HdmvPids.FirstInteractiveGraphics);
            List<M2tsDemuxer.Pes> ics = pes.Where(p => p.Payload[0] == IgSegmentWriter.InteractiveCompositionSegmentType).ToList();

            Assert.Equal(result.DisplaySets.Count, ics.Count);
            Assert.Equal((int)CompositionState.EpochStart, ics[0].Payload[10] >> 6);
            Assert.All(ics.Skip(1), p => Assert.Equal((int)CompositionState.AcquisitionPoint, p.Payload[10] >> 6));
            Assert.All(ics, p => Assert.Equal(0, (p.Payload[8] << 8) | p.Payload[9])); // one composition number
            Assert.Equal(result.DisplaySets.Select(s => s.Pts), ics.Select(p => p.Pts!.Value));
            Assert.Equal(result.DisplaySets.Count, pes.Count(p => p.Payload[0] == IgSegmentWriter.EndSegmentType));
            Assert.All(pes.Where(p => p.Payload[0] is IgSegmentWriter.PaletteSegmentType or IgSegmentWriter.EndSegmentType), p => Assert.Null(p.Dts));
            Assert.All(ics, p => Assert.NotNull(p.Dts));
        }

        [Fact]
        public void PmtAndClipInfoGainTheIgStream()
        {
            (byte[] _, ClipInfo clip, byte[] output, IgInjectionResult result) = Run(6, []);

            ClipStream ig = result.ClipInfo.Streams[^1];
            Assert.Equal(0x1400, ig.Pid);
            Assert.Equal(StreamCodingType.InteractiveGraphics, ig.Attributes.CodingType);
            Assert.Equal(clip.Streams.Count + 1, result.ClipInfo.Streams.Count);
            Assert.Equal((uint)(output.Length / 192), result.ClipInfo.SourcePacketCount);
            ClipInfo reread = ClipInfoReader.Read(ClipInfoWriter.Write(result.ClipInfo));
            Assert.Equal(result.ClipInfo.EpMap.Select(e => e.Spn), reread.EpMap.Select(e => e.Spn)); // PTS is stored to 512 ticks
            Assert.Equal(0x1400, reread.Streams[^1].Pid);

            byte[] pmt = output.AsSpan(192 + 8, 184).ToArray(); // packet 1 is the first PMT
            Assert.Equal(result.PmtPayload, pmt);
            Assert.Contains("91F400F000", Convert.ToHexString(pmt), StringComparison.Ordinal);
        }

        [Fact]
        public void AddsTheIgEntryToTsMuxersPmt()
        {
            // The PMT of the Harbor Lights clip as tsMuxeR 2.7.0 wrote it (video, two AC-3, five PG).
            byte[] payload = new byte[184];
            payload.AsSpan().Fill(0xFF);
            Convert.FromHexString(
                "0002b0630001c10000f001f00c050448444d5688040ffffcfc1bf011f00a050848444d56ff1b142f81f100f00c050441432d338104083c0400"
                + "81f101f00c050441432d3381040828040090f200f00090f201f00090f202f00090f203f00090f204f00011956817").CopyTo(payload, 0);

            byte[] result = IgClipInjector.AddGraphicsToPmt(payload, 0x1400);

            int length = ((result[2] & 0x0F) << 8) | result[3];
            Assert.Equal(0x63 + 5, length);
            byte[] section = result.AsSpan(1, 3 + length).ToArray();
            uint crc = (uint)((section[^4] << 24) | (section[^3] << 16) | (section[^2] << 8) | section[^1]);
            Assert.Equal(Crc32Mpeg2.Compute(section.AsSpan(0, section.Length - 4)), crc);
            Assert.Equal("91F400F000", Convert.ToHexString(section, section.Length - 9, 5));
            Assert.Equal(payload.AsSpan(1, 3 + 0x63 - 4).ToArray()[3..], section.AsSpan(3, 0x63 - 4).ToArray());
            Assert.Equal(0xFF, result[^1]);
        }

        [Fact]
        public void RefusesAClipThatAlreadyHasIg()
        {
            (byte[] m2ts, ClipInfo clip) = SyntheticClip.Build(4);
            ClipInfo withIg = clip with { Streams = [.. clip.Streams, new ClipStream(0x1400, StreamAttributes.InteractiveGraphics("eng"))] };

            Assert.Throws<InvalidDataException>(() =>
                IgClipInjector.Inject(new MemoryStream(m2ts), new MemoryStream(), withIg, DisplaySet(), []));
        }

        [Fact]
        public void RefusesAChapterMarkOffTheEpMap()
        {
            (byte[] m2ts, ClipInfo clip) = SyntheticClip.Build(6);

            Assert.Throws<InvalidDataException>(() =>
                IgClipInjector.Inject(new MemoryStream(m2ts), new MemoryStream(), clip, DisplaySet(), [(uint)((clip.EpMap[3].Pts / 2) + 1)]));
        }
    }
}
