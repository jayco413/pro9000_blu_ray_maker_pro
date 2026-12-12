namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>How serious a <see cref="PlanIssue"/> is.</summary>
    public enum PlanIssueSeverity
    {
        /// <summary>Likely a design mistake, but the disc builds and works.</summary>
        Warning,

        /// <summary>The disc does not build or does not work as designed.</summary>
        Error,
    }
}
