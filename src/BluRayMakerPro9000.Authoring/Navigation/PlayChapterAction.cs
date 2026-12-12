namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>Play a title from one of its chapters.</summary>
    /// <param name="Title">1-based title number.</param>
    /// <param name="Chapter">1-based chapter number.</param>
    public sealed record PlayChapterAction(int Title, int Chapter) : MenuAction;
}
