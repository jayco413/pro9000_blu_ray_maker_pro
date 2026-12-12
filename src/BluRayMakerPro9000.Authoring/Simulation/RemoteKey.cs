namespace BluRayMakerPro9000.Authoring.Simulation
{
    /// <summary>A key of a Blu-ray remote control that <see cref="PlanNavigator.Press"/> simulates.</summary>
    public enum RemoteKey
    {
        /// <summary>Arrow up.</summary>
        Up,

        /// <summary>Arrow down.</summary>
        Down,

        /// <summary>Arrow left.</summary>
        Left,

        /// <summary>Arrow right.</summary>
        Right,

        /// <summary>OK / Enter: activates the selected button.</summary>
        Ok,

        /// <summary>Top Menu (Menu Call): runs the disc's TopMenu object.</summary>
        TopMenu,

        /// <summary>
        /// Pop-up Menu. The disc's interactive graphics are always-on (ADR-0004), so the key does nothing; during a
        /// title the in-film menu is reached with an arrow and OK instead.
        /// </summary>
        PopUpMenu,

        /// <summary>Back / Return. HDMV discs never receive it, so it does nothing.</summary>
        Back,
    }
}
