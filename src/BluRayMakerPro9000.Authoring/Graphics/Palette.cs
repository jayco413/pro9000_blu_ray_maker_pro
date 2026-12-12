namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// A PDS palette: up to 256 entries keyed by id. Entry 0xFF is reserved as transparent (libbluray
    /// <c>overlay.h</c>: "Entry 0xff is always transparent"; interactive-graphics.md section 4.1).
    /// </summary>
    /// <param name="Id">palette_id referenced by IG pages.</param>
    /// <param name="Version">palette_version_number.</param>
    /// <param name="Entries">Defined entries; undefined entries are transparent on the player.</param>
    public sealed record Palette(byte Id, byte Version, IReadOnlyDictionary<byte, PaletteEntry> Entries)
    {
        /// <summary>The index reserved for fully transparent pixels.</summary>
        public const byte TransparentIndex = 0xFF;
    }
}
