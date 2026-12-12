namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// RGB to limited-range YCbCr conversion for graphics palettes. HD planes use BT.709, SD planes BT.601
    /// (interactive-graphics.md section 4.1: FFmpeg picks 709 for heights over 576; limited range per libbluray
    /// <c>overlay.h</c>).
    /// </summary>
    public static class ColorSpace
    {
        /// <summary>Converts straight-alpha RGBA to a palette entry using BT.709 (HD) or BT.601 (SD).</summary>
        public static PaletteEntry ToPaletteEntry(byte r, byte g, byte b, byte a, bool hd)
        {
            (double kr, double kb) = hd ? (0.2126, 0.0722) : (0.299, 0.114);
            double kg = 1.0 - kr - kb;
            double rn = r / 255.0;
            double gn = g / 255.0;
            double bn = b / 255.0;
            double y = (kr * rn) + (kg * gn) + (kb * bn);
            double cb = (bn - y) / (2.0 * (1.0 - kb));
            double cr = (rn - y) / (2.0 * (1.0 - kr));
            return new PaletteEntry(
                Clamp(16.0 + (219.0 * y), 16, 235),
                Clamp(128.0 + (224.0 * cr), 16, 240),
                Clamp(128.0 + (224.0 * cb), 16, 240),
                a);
        }

        /// <summary>Converts a palette entry back to straight-alpha RGBA (0xRRGGBBAA); used for previews and tests.</summary>
        public static uint ToRgba(PaletteEntry entry, bool hd)
        {
            (double kr, double kb) = hd ? (0.2126, 0.0722) : (0.299, 0.114);
            double kg = 1.0 - kr - kb;
            double y = (entry.Y - 16.0) / 219.0;
            double cb = (entry.Cb - 128.0) / 224.0;
            double cr = (entry.Cr - 128.0) / 224.0;
            double r = y + (2.0 * (1.0 - kr) * cr);
            double b = y + (2.0 * (1.0 - kb) * cb);
            double g = (y - (kr * r) - (kb * b)) / kg;
            return ((uint)Clamp(r * 255.0, 0, 255) << 24) | ((uint)Clamp(g * 255.0, 0, 255) << 16)
                | ((uint)Clamp(b * 255.0, 0, 255) << 8) | entry.T;
        }

        private static byte Clamp(double value, int min, int max)
        {
            return (byte)Math.Clamp((int)Math.Round(value, MidpointRounding.AwayFromZero), min, max);
        }
    }
}
