namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>The authoring-level navigation of a disc: titles, menus and what happens at insertion.</summary>
    /// <param name="Titles">Index titles 1..N in order.</param>
    /// <param name="Menus">Menus; <paramref name="TopMenuIndex"/> is the one the Top Menu key shows.</param>
    /// <param name="TopMenuIndex">0-based index of the top menu.</param>
    /// <param name="FirstPlayPlaylist">Optional intro playlist played once before the top menu.</param>
    public sealed record DiscNavigation(
        IReadOnlyList<TitleDefinition> Titles,
        IReadOnlyList<MenuDefinition> Menus,
        int TopMenuIndex = 0,
        ushort? FirstPlayPlaylist = null);
}
