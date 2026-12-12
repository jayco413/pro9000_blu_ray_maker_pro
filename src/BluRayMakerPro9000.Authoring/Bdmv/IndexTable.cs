namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>The contents of index.bdmv: FirstPlay, TopMenu and the titles 1..N.</summary>
    /// <param name="FirstPlay">The object run at disc insertion.</param>
    /// <param name="TopMenu">The object run by the Top Menu key and by JumpTitle 0.</param>
    /// <param name="Titles">Titles in order; title number = index + 1.</param>
    public sealed record IndexTable(IndexEntry FirstPlay, IndexEntry TopMenu, IReadOnlyList<IndexEntry> Titles);
}
