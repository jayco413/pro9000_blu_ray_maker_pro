namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>Switch to another menu (another menu playlist).</summary>
    /// <param name="MenuIndex">0-based index into <see cref="DiscNavigation.Menus"/>.</param>
    /// <param name="ButtonId">Button to preselect in that menu, or null for its first button.</param>
    public sealed record ShowMenuAction(int MenuIndex, ushort? ButtonId = null) : MenuAction;
}
