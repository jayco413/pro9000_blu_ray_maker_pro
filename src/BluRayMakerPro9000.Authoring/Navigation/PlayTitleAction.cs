namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>Play a title from its start.</summary>
    /// <param name="Title">1-based title number.</param>
    public sealed record PlayTitleAction(int Title) : MenuAction;
}
