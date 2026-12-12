namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>One complete IG display set: ICS, palettes and objects (END is implied).</summary>
    /// <param name="Composition">The interactive composition.</param>
    /// <param name="Palettes">Palettes referenced by the pages.</param>
    /// <param name="Objects">Objects referenced by the buttons.</param>
    public sealed record IgDisplaySet(
        InteractiveComposition Composition,
        IReadOnlyList<Palette> Palettes,
        IReadOnlyList<IgObject> Objects);
}
