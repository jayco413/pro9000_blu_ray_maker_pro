namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// No commands: a label or state indicator drawn as a button so it lives in the IG plane. Such buttons are never a
    /// neighbour of a selectable button, so they cannot be selected.
    /// </summary>
    public sealed record NoAction : MenuAction;
}
