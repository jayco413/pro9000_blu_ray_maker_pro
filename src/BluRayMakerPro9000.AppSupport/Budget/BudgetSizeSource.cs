namespace BluRayMakerPro9000.AppSupport.Budget
{
    /// <summary>Where a budget item's size comes from.</summary>
    public enum BudgetSizeSource
    {
        /// <summary>The size of the finished file (a tsMuxeR clip or a built disc's stream file).</summary>
        Measured,

        /// <summary>Estimated from the inputs (menu elementary streams times the mux overhead factor).</summary>
        Estimated,

        /// <summary>Not determinable from the files available.</summary>
        Unknown,
    }
}
