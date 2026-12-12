using BluRayMakerPro9000.Authoring.Bdmv;
using BluRayMakerPro9000.Authoring.Graphics;
using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Tests.TestSupport
{
    /// <summary>Tiny syntactically valid elementary streams for muxer tests (not decodable pictures).</summary>
    internal static class SyntheticStreams
    {
        public static byte[] H264(int frames, int gop, bool withBFrame = false, int idrSize = 3000, int pSize = 600)
        {
            List<byte> stream = [];
            for (int i = 0; i < frames; i++)
            {
                stream.AddRange([0, 0, 0, 1, 0x09, 0x10]);
                bool idr = i % gop == 0;
                if (idr)
                {
                    stream.AddRange([0, 0, 0, 1, 0x67, 0x64, 0x00, 0x29]);
                    stream.AddRange([0, 0, 0, 1, 0x68, 0xEB]);
                    stream.AddRange([0, 0, 1, 0x65, 0x88]); // first_mb 0, slice_type 7 (I)
                    stream.AddRange(Enumerable.Repeat((byte)0x5A, idrSize));
                }
                else
                {
                    bool b = withBFrame && i % gop == 2;
                    stream.AddRange([0, 0, 1, 0x41, b ? (byte)0x9C : (byte)0x98]); // slice_type 6 (B) or 5 (P)
                    stream.AddRange(Enumerable.Repeat((byte)0x5A, pSize));
                }
            }

            return [.. stream];
        }

        public static byte[] Ac3(int frames)
        {
            List<byte> stream = [];
            for (int i = 0; i < frames; i++)
            {
                byte[] frame = new byte[768];
                frame[0] = 0x0B;
                frame[1] = 0x77;
                frame[4] = 0x14; // fscod 0 (48 kHz), frmsizecod 20 (192 kbit/s, 384 words)
                frame[5] = 0x40; // bsid 8, bsmod 0
                frame[6] = 0x40; // acmod 2 (stereo)
                stream.AddRange(frame);
            }

            return [.. stream];
        }

        public static IgDisplaySet Menu()
        {
            IndexedImage image = new(16, 8, Enumerable.Range(0, 128).Select(i => (byte)(i % 3 == 0 ? 0xFF : 1)).ToArray());
            IgButton a = new(1, 100, 100, 1, 2, 1, 1, ButtonStateObjects.Static(0), ButtonStateObjects.Static(1), ButtonStateObjects.Static(2), [HdmvCommands.JumpTitle(1)]);
            IgButton b = new(2, 100, 200, 1, 2, 2, 2, ButtonStateObjects.Static(0), ButtonStateObjects.Static(1), ButtonStateObjects.Static(2), [HdmvCommands.JumpTitle(2)]);
            InteractiveComposition composition = new(1920, 1080, FrameRate.Rate2997,
                [new IgPage(0, 0, [new ButtonOverlapGroup(1, [a]), new ButtonOverlapGroup(2, [b])])]);
            Palette palette = new(0, 0, new Dictionary<byte, PaletteEntry> { [1] = new PaletteEntry(235, 128, 128, 255), [0xFF] = PaletteEntry.Transparent });
            return new IgDisplaySet(composition, [palette], [new IgObject(0, image), new IgObject(1, image), new IgObject(2, image)]);
        }
    }
}
