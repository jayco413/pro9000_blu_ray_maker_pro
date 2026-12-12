namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>A button and its action. Button ids must be unique across the whole disc so PSR10 is unambiguous.</summary>
    /// <param name="ButtonId">IG button_id.</param>
    /// <param name="Action">What the button does.</param>
    public sealed record MenuButtonDefinition(ushort ButtonId, MenuAction Action);
}
