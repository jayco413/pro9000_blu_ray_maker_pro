namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>Switch to another page of the same menu.</summary>
    /// <param name="PageId">Target page id.</param>
    /// <param name="ButtonId">Button to select on the target page, or null for the page default.</param>
    public sealed record ShowPageAction(byte PageId, ushort? ButtonId = null) : MenuAction;
}
