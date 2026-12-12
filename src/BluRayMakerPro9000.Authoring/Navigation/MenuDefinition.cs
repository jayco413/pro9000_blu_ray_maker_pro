namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>One menu: a playlist whose clip carries the IG stream.</summary>
    /// <param name="PlaylistNumber">mpls number of the menu playlist.</param>
    /// <param name="Pages">Pages of the menu's single ICS.</param>
    public sealed record MenuDefinition(ushort PlaylistNumber, IReadOnlyList<MenuPageDefinition> Pages);
}
