namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>The result of quantizing several RGBA images to one shared palette.</summary>
    /// <param name="Palette">The palette (entries 0..254 visible colours, 0xFF transparent).</param>
    /// <param name="Images">The indexed images, in input order.</param>
    /// <param name="IsExact">True if every input colour is represented exactly (at most 255 distinct colours).</param>
    public sealed record QuantizedGraphics(Palette Palette, IReadOnlyList<IndexedImage> Images, bool IsExact);
}
