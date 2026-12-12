namespace BluRayMakerPro9000.AppSupport.Budget
{
    /// <summary>The size of one menu clip.</summary>
    /// <param name="Index">Menu index in the plan.</param>
    /// <param name="Id">The plan's menu id.</param>
    /// <param name="Bytes">Size in bytes (0 when <paramref name="Source"/> is Unknown).</param>
    /// <param name="Source">Measured from a built disc, estimated from the menu's video and audio, or unknown.</param>
    /// <param name="Detail">How the size was found, in a sentence.</param>
    public sealed record MenuBudgetItem(int Index, string Id, long Bytes, BudgetSizeSource Source, string Detail);
}
