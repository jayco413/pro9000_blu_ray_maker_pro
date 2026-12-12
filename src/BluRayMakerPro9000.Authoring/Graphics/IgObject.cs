namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>One graphics object (ODS content) referenced by button states.</summary>
    /// <param name="Id">object_id (0..4095 for IG; animations use consecutive ids).</param>
    /// <param name="Image">The indexed bitmap.</param>
    /// <param name="Version">object_version_number.</param>
    public sealed record IgObject(ushort Id, IndexedImage Image, byte Version = 0);
}
