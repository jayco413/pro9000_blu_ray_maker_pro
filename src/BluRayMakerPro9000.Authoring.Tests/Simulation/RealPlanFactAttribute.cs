namespace BluRayMakerPro9000.Authoring.Tests.Simulation
{
    /// <summary>
    /// A fact that runs only when <c>BDMAKER_REAL_PLAN</c> names an existing disc plan (<c>disc-plan.json</c> of a real
    /// production, used read-only); skipped otherwise.
    /// </summary>
    public sealed class RealPlanFactAttribute : FactAttribute
    {
        /// <summary>The variable that names the real disc plan.</summary>
        public const string PlanVariable = "BDMAKER_REAL_PLAN";

        public RealPlanFactAttribute()
        {
            if (PlanPath is null)
            {
                Skip = $"{PlanVariable} does not name an existing disc-plan.json; the real-plan tests need one.";
            }
        }

        /// <summary>Gets the real plan's path, or <c>null</c> when it is not configured or missing.</summary>
        public static string? PlanPath
        {
            get
            {
                string? path = Environment.GetEnvironmentVariable(PlanVariable);
                return !string.IsNullOrWhiteSpace(path) && File.Exists(path.Trim()) ? path.Trim() : null;
            }
        }
    }
}
