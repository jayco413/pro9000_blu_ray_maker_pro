namespace BluRayMakerPro9000.AppSupport.Budget
{
    /// <summary>The size of one title's clip.</summary>
    /// <param name="Number">1-based title number.</param>
    /// <param name="Id">The plan's title id.</param>
    /// <param name="Label">The plan's title label.</param>
    /// <param name="Clip">The clip stem (<c>&lt;clips&gt;/&lt;Clip&gt;_bd/BDMV/STREAM</c>).</param>
    /// <param name="StreamDirectory">The folder searched for the clip's <c>*.m2ts</c> files.</param>
    /// <param name="Files">The stream files found.</param>
    /// <param name="Bytes">Their total size in bytes (0 when none was found).</param>
    /// <param name="Source">Measured, or Unknown when no stream file was found.</param>
    public sealed record TitleBudgetItem(
        int Number,
        string Id,
        string Label,
        string Clip,
        string StreamDirectory,
        IReadOnlyList<string> Files,
        long Bytes,
        BudgetSizeSource Source);
}
