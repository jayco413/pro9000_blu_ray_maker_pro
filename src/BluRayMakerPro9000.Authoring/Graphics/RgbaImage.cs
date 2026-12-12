namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>An 8-bit RGBA image with straight (non-premultiplied) alpha, rows top to bottom.</summary>
    public sealed class RgbaImage
    {
        /// <summary>Creates an image over <paramref name="pixels"/> (4 bytes per pixel: R, G, B, A).</summary>
        /// <exception cref="ArgumentException">The buffer size does not match the dimensions.</exception>
        public RgbaImage(int width, int height, byte[] pixels)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException($"Invalid image size {width}x{height}.");
            }

            ArgumentNullException.ThrowIfNull(pixels);
            if (pixels.Length != width * height * 4)
            {
                throw new ArgumentException($"Expected {width * height * 4} bytes for {width}x{height} RGBA, got {pixels.Length}.", nameof(pixels));
            }

            Width = width;
            Height = height;
            Pixels = pixels;
        }

        /// <summary>Gets the width in pixels.</summary>
        public int Width { get; }

        /// <summary>Gets the height in pixels.</summary>
        public int Height { get; }

        /// <summary>Gets the pixel bytes (R, G, B, A per pixel).</summary>
        public byte[] Pixels { get; }

        /// <summary>Returns the pixel at (x, y) packed as 0xRRGGBBAA.</summary>
        public uint GetPixel(int x, int y)
        {
            int i = ((y * Width) + x) * 4;
            return ((uint)Pixels[i] << 24) | ((uint)Pixels[i + 1] << 16) | ((uint)Pixels[i + 2] << 8) | Pixels[i + 3];
        }
    }
}
