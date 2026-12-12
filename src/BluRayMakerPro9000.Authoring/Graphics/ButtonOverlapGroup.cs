namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>
    /// A button overlap group: buttons sharing one screen area, of which one is enabled at a time
    /// (interactive-graphics.md section 3.4). Normal menus use one button per group.
    /// </summary>
    /// <param name="DefaultValidButtonId">Button shown when the page starts; 0xFFFF for none.</param>
    /// <param name="Buttons">The buttons of the group.</param>
    public sealed record ButtonOverlapGroup(ushort DefaultValidButtonId, IReadOnlyList<IgButton> Buttons);
}
