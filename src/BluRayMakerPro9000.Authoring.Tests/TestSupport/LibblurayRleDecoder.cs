namespace BluRayMakerPro9000.Authoring.Tests.TestSupport
{
    /// <summary>
    /// A line-for-line port of libbluray 1.5.2 <c>decoders/pg_decode.c</c> <c>_decode_rle</c>: it decodes the RLE
    /// into pixels, counting runs across the width exactly as libbluray does, and fails on too many or missing
    /// pixels. Used to prove our encoder output is what the reference player decodes.
    /// </summary>
    internal static class LibblurayRleDecoder
    {
        public static byte[] Decode(byte[] rle, int width, int height)
        {
            long pixelsLeft = (long)width * height;
            byte[] pixels = new byte[width * height];
            int position = 0;
            int bitPosition = 0;

            uint Read(int bits)
            {
                uint value = 0;
                for (int i = 0; i < bits; i++)
                {
                    int b = (rle[bitPosition >> 3] >> (7 - (bitPosition & 7))) & 1;
                    value = (value << 1) | (uint)b;
                    bitPosition++;
                }

                return value;
            }

            while (bitPosition < rle.Length * 8)
            {
                uint len = 1;
                uint color = Read(8);
                if (color == 0)
                {
                    if (Read(1) == 0)
                    {
                        len = Read(1) == 0 ? Read(6) : Read(14);
                    }
                    else
                    {
                        len = Read(1) == 0 ? Read(6) : Read(14);
                        color = Read(8);
                    }
                }

                pixelsLeft -= len;
                if (pixelsLeft < 0)
                {
                    throw new InvalidDataException($"too many pixels ({-pixelsLeft})");
                }

                for (uint i = 0; i < len; i++)
                {
                    pixels[position++] = (byte)color;
                }
            }

            if (pixelsLeft > 0)
            {
                throw new InvalidDataException($"missing {pixelsLeft} pixels");
            }

            return pixels;
        }
    }
}
