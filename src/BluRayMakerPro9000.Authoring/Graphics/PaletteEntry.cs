namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// One PDS palette entry: limited-range Y, Cr, Cb and transparency T (0 = transparent, 255 = opaque), in the
    /// on-disc order Y, Cr, Cb, T (interactive-graphics.md section 4.1).
    /// </summary>
    /// <param name="Y">Luma, 16..235.</param>
    /// <param name="Cr">Red-difference chroma, 16..240.</param>
    /// <param name="Cb">Blue-difference chroma, 16..240.</param>
    /// <param name="T">Opacity.</param>
    public readonly record struct PaletteEntry(byte Y, byte Cr, byte Cb, byte T)
    {
        /// <summary>The fully transparent entry (black, T = 0).</summary>
        public static readonly PaletteEntry Transparent = new(16, 128, 128, 0);
    }
}
