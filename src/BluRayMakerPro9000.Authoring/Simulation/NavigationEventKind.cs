namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>The kind of a <see cref="NavigationEvent"/>.</summary>
    public enum NavigationEventKind
    {
        /// <summary>A menu clip started (or started again after a loop): page 0 is shown.</summary>
        MenuStarted,

        /// <summary>The menu clip reached its end and its movie object loops it.</summary>
        MenuLooped,

        /// <summary>A button command changed the page.</summary>
        PageShown,

        /// <summary>The selection moved to a button.</summary>
        ButtonSelected,

        /// <summary>A button was activated (OK, or automatically for an auto-action button).</summary>
        ButtonActivated,

        /// <summary>EnableButton made a button the visible one of its overlap group.</summary>
        ButtonEnabled,

        /// <summary>DisableButton hid a button.</summary>
        ButtonDisabled,

        /// <summary>A general-purpose register changed.</summary>
        RegisterChanged,

        /// <summary>A title started playing.</summary>
        TitleStarted,

        /// <summary>A title reached its end.</summary>
        TitleEnded,

        /// <summary>A title was left before its end (Top Menu key or the in-film menu).</summary>
        TitleLeft,

        /// <summary>The player stopped (a movie object ran off its end or used an unsupported command).</summary>
        PlaybackStopped,

        /// <summary>A command was ignored the way a player ignores it (for example PlayPL in a button).</summary>
        CommandIgnored,
    }
}
