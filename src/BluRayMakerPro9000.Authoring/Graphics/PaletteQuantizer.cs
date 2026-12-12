namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// Quantizes RGBA images to one shared 8-bit palette for an IG page (every button on a page uses the page's
    /// single palette; interactive-graphics.md section 3.3).
    /// </summary>
    /// <remarks>
    /// Fully transparent pixels map to the reserved index 0xFF. If the images hold at most 255 other distinct
    /// colours they are kept exactly; otherwise a deterministic median cut over (R, G, B, A) builds 255 colours and
    /// each distinct input colour maps to the nearest one in premultiplied space. The palette is converted to
    /// limited-range YCbCr (BT.709 for HD planes).
    /// </remarks>
    public static class PaletteQuantizer
    {
        /// <summary>The number of visible colours available (0..254; 0xFF is transparent).</summary>
        public const int MaxVisibleColors = 255;

        /// <summary>Quantizes <paramref name="images"/> to one palette.</summary>
        /// <param name="images">Images sharing the palette.</param>
        /// <param name="paletteId">palette_id to assign.</param>
        /// <param name="hd">True for HD planes (BT.709), false for SD (BT.601).</param>
        /// <param name="maxColors">Visible colour budget, 1..255.</param>
        public static QuantizedGraphics Quantize(IReadOnlyList<RgbaImage> images, byte paletteId, bool hd, int maxColors = MaxVisibleColors)
        {
            ArgumentNullException.ThrowIfNull(images);
            if (maxColors is < 1 or > MaxVisibleColors)
            {
                throw new ArgumentOutOfRangeException(nameof(maxColors), maxColors, "1..255 visible colours.");
            }

            Dictionary<uint, long> histogram = [];
            foreach (RgbaImage image in images)
            {
                for (int i = 0; i < image.Pixels.Length; i += 4)
                {
                    if (image.Pixels[i + 3] == 0)
                    {
                        continue;
                    }

                    uint key = ((uint)image.Pixels[i] << 24) | ((uint)image.Pixels[i + 1] << 16)
                        | ((uint)image.Pixels[i + 2] << 8) | image.Pixels[i + 3];
                    histogram[key] = histogram.GetValueOrDefault(key) + 1;
                }
            }

            List<(uint Color, long Count)> colors = histogram.Select(kv => (kv.Key, kv.Value)).OrderBy(c => c.Key).ToList();
            bool exact = colors.Count <= maxColors;
            List<uint> paletteColors = exact ? colors.Select(c => c.Color).ToList() : MedianCut(colors, maxColors);

            Dictionary<uint, byte> map = [];
            foreach ((uint color, long _) in colors)
            {
                map[color] = exact ? (byte)paletteColors.BinarySearch(color) : Nearest(paletteColors, color);
            }

            List<IndexedImage> indexed = [];
            foreach (RgbaImage image in images)
            {
                byte[] indices = new byte[image.Width * image.Height];
                for (int p = 0; p < indices.Length; p++)
                {
                    int i = p * 4;
                    if (image.Pixels[i + 3] == 0)
                    {
                        indices[p] = Palette.TransparentIndex;
                        continue;
                    }

                    uint key = ((uint)image.Pixels[i] << 24) | ((uint)image.Pixels[i + 1] << 16)
                        | ((uint)image.Pixels[i + 2] << 8) | image.Pixels[i + 3];
                    indices[p] = map[key];
                }

                indexed.Add(new IndexedImage(image.Width, image.Height, indices));
            }

            SortedDictionary<byte, PaletteEntry> entries = [];
            for (int i = 0; i < paletteColors.Count; i++)
            {
                uint c = paletteColors[i];
                entries[(byte)i] = ColorSpace.ToPaletteEntry((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c, hd);
            }

            entries[Palette.TransparentIndex] = PaletteEntry.Transparent;
            return new QuantizedGraphics(new Palette(paletteId, 0, entries), indexed, exact);
        }

        private static List<uint> MedianCut(List<(uint Color, long Count)> colors, int maxColors)
        {
            List<List<(uint Color, long Count)>> boxes = [colors];
            while (boxes.Count < maxColors)
            {
                int best = -1;
                double bestScore = 0;
                int bestChannel = 0;
                for (int b = 0; b < boxes.Count; b++)
                {
                    if (boxes[b].Count < 2)
                    {
                        continue;
                    }

                    (int channel, int range) = WidestChannel(boxes[b]);
                    double score = range * (double)boxes[b].Sum(c => c.Count);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = b;
                        bestChannel = channel;
                    }
                }

                if (best < 0)
                {
                    break;
                }

                List<(uint Color, long Count)> box = boxes[best]
                    .OrderBy(c => Channel(c.Color, bestChannel)).ThenBy(c => c.Color).ToList();
                long half = box.Sum(c => c.Count) / 2;
                long running = 0;
                int split = 1;
                for (int i = 0; i < box.Count - 1; i++)
                {
                    running += box[i].Count;
                    split = i + 1;
                    if (running >= half)
                    {
                        break;
                    }
                }

                boxes[best] = box.GetRange(0, split);
                boxes.Insert(best + 1, box.GetRange(split, box.Count - split));
            }

            return boxes.Select(Average).ToList();
        }

        private static (int Channel, int Range) WidestChannel(List<(uint Color, long Count)> box)
        {
            int bestChannel = 0;
            int bestRange = -1;
            for (int channel = 0; channel < 4; channel++)
            {
                int min = 255;
                int max = 0;
                foreach ((uint color, long _) in box)
                {
                    int v = Channel(color, channel);
                    min = Math.Min(min, v);
                    max = Math.Max(max, v);
                }

                if (max - min > bestRange)
                {
                    bestRange = max - min;
                    bestChannel = channel;
                }
            }

            return (bestChannel, bestRange);
        }

        private static uint Average(List<(uint Color, long Count)> box)
        {
            // RGB is averaged with alpha weighting so faint edge pixels do not pull the colour; A by count.
            double r = 0, g = 0, b = 0, a = 0, colorWeight = 0, count = 0;
            foreach ((uint color, long n) in box)
            {
                double alpha = Channel(color, 3);
                double w = n * alpha;
                r += Channel(color, 0) * w;
                g += Channel(color, 1) * w;
                b += Channel(color, 2) * w;
                a += alpha * n;
                colorWeight += w;
                count += n;
            }

            static uint Round(double v) => (uint)Math.Clamp((int)Math.Round(v, MidpointRounding.AwayFromZero), 0, 255);
            return (Round(r / colorWeight) << 24) | (Round(g / colorWeight) << 16) | (Round(b / colorWeight) << 8)
                | Math.Max(1u, Round(a / count));
        }

        private static byte Nearest(List<uint> palette, uint color)
        {
            int best = 0;
            long bestDistance = long.MaxValue;
            for (int i = 0; i < palette.Count; i++)
            {
                long d = Distance(palette[i], color);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }

            return (byte)best;
        }

        private static long Distance(uint x, uint y)
        {
            long ax = Channel(x, 3);
            long ay = Channel(y, 3);
            long d = 0;
            for (int channel = 0; channel < 3; channel++)
            {
                long diff = (Channel(x, channel) * ax) - (Channel(y, channel) * ay);
                d += diff * diff;
            }

            long da = (ax - ay) * 255;
            return d + (da * da);
        }

        private static int Channel(uint color, int channel) => (int)((color >> (24 - (8 * channel))) & 0xFF);
    }
}
