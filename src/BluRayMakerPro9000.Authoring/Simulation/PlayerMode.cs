namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>What the simulated player is doing.</summary>
    public enum PlayerMode
    {
        /// <summary><see cref="PlanNavigator.Start"/> has not been called.</summary>
        NotStarted,

        /// <summary>A menu clip is playing with its interactive graphics.</summary>
        Menu,

        /// <summary>A title is playing.</summary>
        Title,

        /// <summary>
        /// A movie object ran off its end (or hit an unsupported command): a real player stops. Only the Top Menu key
        /// gets out of this state.
        /// </summary>
        Stopped,
    }
}
