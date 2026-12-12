namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// Run-length encodes an indexed image in the PG/IG object format decoded by libbluray
    /// <c>decoders/pg_decode.c</c> <c>_decode_rle</c> (interactive-graphics.md section 4.3).
    /// </summary>
    /// <remarks>
    /// Codes: <c>CC</c> one pixel of colour CC != 0; <c>00 0L</c> / <c>00 4L LL</c> L pixels of colour 0 (6- or
    /// 14-bit L); <c>00 8L CC</c> / <c>00 CL LL CC</c> L pixels of colour CC; <c>00 00</c> end of line. Runs
    /// never cross a line and every line, including the last, ends with <c>00 00</c>. Literal bytes are used only
    /// for runs of 1-2 pixels of a non-zero colour, as BDSup2Sub does.
    /// </remarks>
    public static class RleEncoder
    {
        private const int MaxRun = 16383;

        /// <summary>Encodes <paramref name="image"/>.</summary>
        public static byte[] Encode(IndexedImage image)
        {
            ArgumentNullException.ThrowIfNull(image);
            List<byte> output = new(image.Width * image.Height / 4);
            for (int y = 0; y < image.Height; y++)
            {
                int row = y * image.Width;
                int x = 0;
                while (x < image.Width)
                {
                    byte color = image.Indices[row + x];
                    int run = 1;
                    while (x + run < image.Width && run < MaxRun && image.Indices[row + x + run] == color)
                    {
                        run++;
                    }

                    WriteRun(output, color, run);
                    x += run;
                }

                output.Add(0);
                output.Add(0);
            }

            return output.ToArray();
        }

        private static void WriteRun(List<byte> output, byte color, int run)
        {
            if (color != 0 && run <= 2)
            {
                for (int i = 0; i < run; i++)
                {
                    output.Add(color);
                }

                return;
            }

            output.Add(0);
            if (color == 0)
            {
                if (run < 64)
                {
                    output.Add((byte)run);
                }
                else
                {
                    output.Add((byte)(0x40 | (run >> 8)));
                    output.Add((byte)run);
                }

                return;
            }

            if (run < 64)
            {
                output.Add((byte)(0x80 | run));
            }
            else
            {
                output.Add((byte)(0xC0 | (run >> 8)));
                output.Add((byte)run);
            }

            output.Add(color);
        }
    }
}
