namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// GPR allocation of the navigation compiler (hdmv-navigation.md section 3: GPRs are not reset on title change,
    /// so FirstPlay initialises every one of them).
    /// </summary>
    public static class NavigationRegisters
    {
        /// <summary>PlayListMark index the next title starts at (0 = beginning); reset after use.</summary>
        public const int StartMark = 0;

        /// <summary>1 while "play all" chains titles.</summary>
        public const int PlayAll = 1;

        /// <summary>Index of the menu to return to after a title.</summary>
        public const int ReturnMenu = 2;

        /// <summary>Button id to preselect when a menu is shown (0xFFFF = menu default).</summary>
        public const int ReturnButton = 3;

        /// <summary>1 when a title ended and the TopMenu object must return to <see cref="ReturnMenu"/>.</summary>
        public const int ReturnPending = 4;

        /// <summary>
        /// Audio choice for titles with a selectable audio track: the 1-based primary audio stream number (FirstPlay sets
        /// 1). Shared by all titles (GPRs survive title changes).
        /// </summary>
        public const int AudioChoice = 5;

        /// <summary>Subtitle choice: 0 = off (FirstPlay default), n = PG stream n; shared by all titles.</summary>
        public const int SubtitleChoice = 6;

        /// <summary>
        /// Page the viewer is on in a menu with page restore (0 = page 0). Set by every page-change button, cleared by
        /// every button that leaves the menu; the menu object re-applies it when the menu clip loops.
        /// </summary>
        public const int ResumePage = 7;

        /// <summary>Button to select when <see cref="ResumePage"/> is re-applied.</summary>
        public const int ResumeButton = 8;

        /// <summary>The "no button" value.</summary>
        public const uint NoButton = 0xFFFF;
    }
}
