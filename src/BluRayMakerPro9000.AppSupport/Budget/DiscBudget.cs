namespace BluRayMakerPro9000.AppSupport.Budget
{
    /// <summary>
    /// The byte budget of a disc plan: title and menu sizes, the reserve, an optional measurement of a built disc, and
    /// what is left of the capacity after the safety margin. All values are bytes (disc-capacity.md rule 2).
    /// </summary>
    /// <param name="Titles">One item per title, in title order.</param>
    /// <param name="Menus">One item per menu, in menu order.</param>
    /// <param name="TitleBytes">Sum of the title clips.</param>
    /// <param name="MenuBytes">Sum of the menu clips whose size is known.</param>
    /// <param name="ReserveBytes">The flat reserve counted in <paramref name="PlannedBytes"/>.</param>
    /// <param name="PlannedBytes">Titles + menus + reserve.</param>
    /// <param name="MeasuredBytes">Size of the built disc folder or ISO, or null when none was measured.</param>
    /// <param name="UsedBytes">The figure the budget is judged by: the measurement when there is one, else the plan.</param>
    /// <param name="CapacityBytes">Disc capacity.</param>
    /// <param name="SafetyMarginBytes">Bytes kept free (capacity x margin fraction, rounded down as in disc-capacity.md: 750,759,444 bytes for a BD-25 at 3 %).</param>
    /// <param name="UsableBytes">Capacity minus the safety margin.</param>
    /// <param name="Problems">Missing clips, menus without a size, an unreadable disc path.</param>
    public sealed record DiscBudget(
        IReadOnlyList<TitleBudgetItem> Titles,
        IReadOnlyList<MenuBudgetItem> Menus,
        long TitleBytes,
        long MenuBytes,
        long ReserveBytes,
        long PlannedBytes,
        long? MeasuredBytes,
        long UsedBytes,
        long CapacityBytes,
        long SafetyMarginBytes,
        long UsableBytes,
        IReadOnlyList<string> Problems)
    {
        /// <summary>Gets the bytes left before the safety margin is touched (negative when over budget).</summary>
        public long RemainingBytes => UsableBytes - UsedBytes;

        /// <summary>Gets how many bytes are over the usable budget (0 when within it).</summary>
        public long OverBudgetBytes => Math.Max(0, UsedBytes - UsableBytes);

        /// <summary>Gets whether the used bytes eat into the safety margin.</summary>
        public bool IsOverBudget => UsedBytes > UsableBytes;

        /// <summary>Gets whether the used bytes do not fit the disc at all.</summary>
        public bool ExceedsCapacity => UsedBytes > CapacityBytes;

        /// <summary>Gets whether every title clip was found and every menu size is known.</summary>
        public bool IsComplete => Titles.All(t => t.Source != BudgetSizeSource.Unknown) && Menus.All(m => m.Source != BudgetSizeSource.Unknown);

        /// <summary>Gets the share of the capacity used (0-1+).</summary>
        public double FractionUsed => CapacityBytes == 0 ? 0 : (double)UsedBytes / CapacityBytes;
    }
}
