namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>One page of a menu.</summary>
    /// <param name="PageId">IG page_id; page 0 is shown first.</param>
    /// <param name="Buttons">Buttons on the page.</param>
    public sealed record MenuPageDefinition(byte PageId, IReadOnlyList<MenuButtonDefinition> Buttons);
}
