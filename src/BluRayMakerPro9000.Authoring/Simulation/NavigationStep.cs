namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>The result of one simulated input (a key, the end of a title or a menu-clip loop).</summary>
    /// <param name="Trigger">What caused the step, e.g. <c>Start</c>, <c>Press Down</c>, <c>End of title</c>.</param>
    /// <param name="Events">What happened, in order.</param>
    /// <param name="State">The state after the step.</param>
    /// <param name="NoOpReason">Why nothing happened, or null when the step changed something.</param>
    public sealed record NavigationStep(
        string Trigger,
        IReadOnlyList<NavigationEvent> Events,
        NavigatorSnapshot State,
        string? NoOpReason)
    {
        /// <summary>Gets whether the step did nothing.</summary>
        public bool IsNoOp => NoOpReason is not null;

        /// <summary>Gets the title started in this step, or null.</summary>
        public NavigationEvent? TitleStarted => Events.LastOrDefault(e => e.Kind == NavigationEventKind.TitleStarted);
    }
}
