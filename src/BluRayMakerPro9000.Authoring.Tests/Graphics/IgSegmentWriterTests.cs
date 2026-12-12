using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Tests.TestSupport;

namespace BluRayMakerPro9000.Authoring.Tests.Graphics
{
    public sealed class IgSegmentWriterTests
    {
        [Fact]
        public void ReproducesThe151ByteIcsExample()
        {
            // interactive-graphics.md section 3.5.
            const string expected =
                "18 0094 0780 0438 10 0000 80 C0 000088"
                + "00 00 00000000 00 00000000 000000 01"
                + "00 00 0000000000000000 0000 0000 00 0000 FFFF 00 02"
                + "0000 01"
                + "0000 FFFF 00 02F8 02BC 0000 0001 0000 0001 0000 0000 00 FF 0001 0001 00 FF 0002 0002"
                + "0001 21810000 00000001 00000000"
                + "0001 01"
                + "0001 FFFF 00 02F8 0320 0000 0001 0001 0001 0003 0003 00 FF 0004 0004 00 FF 0005 0005"
                + "0001 21810000 00000002 00000000";
            IgButton first = new(0, 760, 700, 0, 1, 0, 1,
                ButtonStateObjects.Static(0), ButtonStateObjects.Static(1), ButtonStateObjects.Static(2),
                [HdmvCommands.JumpTitle(1)]);
            IgButton second = new(1, 760, 800, 0, 1, 1, 1,
                ButtonStateObjects.Static(3), ButtonStateObjects.Static(4), ButtonStateObjects.Static(5),
                [HdmvCommands.JumpTitle(2)]);
            IgPage page = new(0, 0, [new ButtonOverlapGroup(0, [first]), new ButtonOverlapGroup(1, [second])], DefaultSelectedButtonId: 0);
            InteractiveComposition composition = new(1920, 1080, FrameRate.Rate23976, [page]);

            IReadOnlyList<byte[]> segments = IgSegmentWriter.WriteIcs(composition);

            Assert.Single(segments);
            Assert.Equal(151, segments[0].Length);
            Assert.Equal(Hex.Format(Hex.Parse(expected)), Hex.Format(segments[0]));
        }

        [Fact]
        public void LargeObjectsAreFragmentedAsLibblurayJoinsThem()
        {
            // 1000x1000 of alternating colours does not compress: about 1 MB of RLE, so many fragments.
            byte[] pixels = new byte[1000 * 1000];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = (byte)(1 + (i % 2));
            }

            IndexedImage image = new(1000, 1000, pixels);
            IReadOnlyList<byte[]> fragments = IgSegmentWriter.WriteOds(new IgObject(7, image));

            Assert.True(fragments.Count > 1);
            Assert.All(fragments, f => Assert.True(f.Length - 3 <= IgSegmentWriter.MaxSegmentPayload));
            Assert.Equal(0x80, fragments[0][6]);
            Assert.Equal(0x40, fragments[^1][6]);
            Assert.All(fragments.Skip(1).SkipLast(1), f => Assert.Equal(0x00, f[6]));

            // Join exactly like graphics_processor.c (data_pos = 7) and decode like pg_decode.c.
            List<byte> joined = [.. fragments[0]];
            foreach (byte[] fragment in fragments.Skip(1))
            {
                joined.AddRange(fragment.Skip(7));
            }

            int dataLength = (joined[7] << 16) | (joined[8] << 8) | joined[9];
            Assert.Equal(joined.Count - 10, dataLength);
            int width = (joined[10] << 8) | joined[11];
            int height = (joined[12] << 8) | joined[13];
            byte[] decoded = LibblurayRleDecoder.Decode([.. joined.Skip(14)], width, height);
            Assert.Equal(pixels, decoded);
        }

        [Fact]
        public void LargeIcsIsFragmentedWithRepeatedHeaders()
        {
            List<HdmvCommand> manyCommands = Enumerable.Repeat(HdmvCommands.Nop(), 3000).ToList();
            IgButton button = new(0, 0, 0, 0, 0, 0, 0, ButtonStateObjects.None, ButtonStateObjects.None, ButtonStateObjects.None, manyCommands);
            List<ButtonOverlapGroup> groups = [new ButtonOverlapGroup(0, [button]), new ButtonOverlapGroup(1, [button with { Id = 1, UpButtonId = 1, DownButtonId = 1, LeftButtonId = 1, RightButtonId = 1 }])];
            InteractiveComposition composition = new(1920, 1080, FrameRate.Rate2997, [new IgPage(0, 0, groups)]);

            IReadOnlyList<byte[]> fragments = IgSegmentWriter.WriteIcs(composition);

            Assert.Equal(2, fragments.Count);
            Assert.Equal(fragments[0].AsSpan(3, 8).ToArray(), fragments[1].AsSpan(3, 8).ToArray());
            Assert.Equal(0x80, fragments[0][11]);
            Assert.Equal(0x40, fragments[1][11]);
            int total = (fragments[0][12] << 16) | (fragments[0][13] << 8) | fragments[0][14];
            Assert.Equal(fragments[0].Length - 15 + fragments[1].Length - 12, total);
        }

        [Fact]
        public void WritesPaletteAndEndSegments()
        {
            Palette palette = new(0, 0, new Dictionary<byte, PaletteEntry> { [0xFF] = PaletteEntry.Transparent, [1] = new PaletteEntry(235, 128, 128, 255) });
            Assert.Equal("14000c00000 1eb8080ff ff10808000".Replace(" ", ""), Hex.Format(IgSegmentWriter.WritePds(palette)));
            Assert.Equal("800000", Hex.Format(IgSegmentWriter.WriteEnd()));
        }
    }
}
