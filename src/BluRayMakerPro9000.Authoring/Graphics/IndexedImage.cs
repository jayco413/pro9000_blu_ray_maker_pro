namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>An 8-bit palette-indexed image, rows top to bottom: the content of one ODS object.</summary>
    public sealed class IndexedImage
    {
        /// <summary>Creates an image over <paramref name="indices"/>.</summary>
        /// <exception cref="ArgumentException">The buffer size does not match the dimensions.</exception>
        public IndexedImage(int width, int height, byte[] indices)
        {
            if (width is <= 0 or > 4096 || height is <= 0 or > 4096)
            {
                // Object size limit 4096x4096 (interactive-graphics.md section 4.2).
                throw new ArgumentException($"Invalid object size {width}x{height}.");
            }

            ArgumentNullException.ThrowIfNull(indices);
            if (indices.Length != width * height)
            {
                throw new ArgumentException($"Expected {width * height} indices, got {indices.Length}.", nameof(indices));
            }

            Width = width;
            Height = height;
            Indices = indices;
        }

        /// <summary>Gets the width in pixels.</summary>
        public int Width { get; }

        /// <summary>Gets the height in pixels.</summary>
        public int Height { get; }

        /// <summary>Gets the palette indices.</summary>
        public byte[] Indices { get; }
    }
}
