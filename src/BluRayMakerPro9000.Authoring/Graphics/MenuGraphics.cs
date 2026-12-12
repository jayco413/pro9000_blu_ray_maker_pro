namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>The encoded graphics of one menu.</summary>
    /// <param name="DisplaySet">The IG display set to mux.</param>
    /// <param name="PaletteIsExact">True if no colour had to be approximated.</param>
    /// <param name="IndexedImages">The quantized images in object-id order (for previews and checks).</param>
    public sealed record MenuGraphics(IgDisplaySet DisplaySet, bool PaletteIsExact, IReadOnlyList<IndexedImage> IndexedImages);
}
