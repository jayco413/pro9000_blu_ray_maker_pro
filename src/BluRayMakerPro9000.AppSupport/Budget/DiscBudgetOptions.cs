using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.AppSupport.Budget
{
    /// <summary>Inputs of <see cref="DiscBudgetCalculator"/>.</summary>
    /// <param name="ClipsDirectory">Folder holding the tsMuxeR outputs <c>&lt;clip&gt;_bd/BDMV/STREAM/*.m2ts</c> (the folder <c>bdmaker disc build --clips</c> reads).</param>
    /// <param name="PlanDirectory">Folder the plan's relative paths are relative to (menu video and audio), or null to skip menu estimates.</param>
    /// <param name="BuiltDiscPath">A built disc root folder or an ISO image to measure, or null.</param>
    /// <param name="CapacityBytes">Disc capacity (default BD-25, 25,025,314,816 bytes).</param>
    /// <param name="SafetyMarginFraction">Share of the capacity kept free (disc-capacity.md rule 3: 0.03).</param>
    /// <param name="ReserveBytes">
    /// Flat reserve for UDF structures, navigation files and other small files when no built disc is measured
    /// (disc-capacity.md rule 5: 100 MB).
    /// </param>
    /// <param name="MenuMuxOverheadFactor">m2ts bytes per elementary-stream byte for menu estimates (disc-capacity.md rule 4: 1.05).</param>
    public sealed record DiscBudgetOptions(
        string ClipsDirectory,
        string? PlanDirectory = null,
        string? BuiltDiscPath = null,
        long CapacityBytes = DomainLimits.Bd25CapacityBytes,
        double SafetyMarginFraction = DiscBudgetOptions.DefaultSafetyMarginFraction,
        long ReserveBytes = DiscBudgetOptions.DefaultReserveBytes,
        double MenuMuxOverheadFactor = DiscBudgetOptions.DefaultMenuMuxOverheadFactor)
    {
        /// <summary>The default safety margin (3 % of the capacity).</summary>
        public const double DefaultSafetyMarginFraction = 0.03;

        /// <summary>The default flat reserve (100 MB).</summary>
        public const long DefaultReserveBytes = 100_000_000;

        /// <summary>The default mux overhead factor for menu estimates.</summary>
        public const double DefaultMenuMuxOverheadFactor = 1.05;
    }
}
