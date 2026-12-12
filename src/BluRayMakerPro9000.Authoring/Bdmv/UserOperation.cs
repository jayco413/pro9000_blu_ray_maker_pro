namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>
    /// User operations of the 64-bit UO_mask_table; the value is the bit index counted from the MSB of the first
    /// byte (libbluray <c>bdnav/uo_mask.c</c>; bdmv-file-formats.md section 3.9).
    /// </summary>
    public enum UserOperation
    {
        /// <summary>Menu Call (Top Menu / Pop-up key).</summary>
        MenuCall = 0,

        /// <summary>Title Search.</summary>
        TitleSearch = 1,

        /// <summary>Chapter Search.</summary>
        ChapterSearch = 2,

        /// <summary>Time Search.</summary>
        TimeSearch = 3,

        /// <summary>Skip to next point.</summary>
        SkipToNextPoint = 4,

        /// <summary>Skip back to previous point.</summary>
        SkipBackToPreviousPoint = 5,

        /// <summary>Play FirstPlay.</summary>
        PlayFirstPlay = 6,

        /// <summary>Stop.</summary>
        Stop = 7,

        /// <summary>Pause on.</summary>
        PauseOn = 8,

        /// <summary>Pause off.</summary>
        PauseOff = 9,

        /// <summary>Still off.</summary>
        StillOff = 10,

        /// <summary>Forward play (fast forward).</summary>
        ForwardPlay = 11,

        /// <summary>Backward play (rewind).</summary>
        BackwardPlay = 12,

        /// <summary>Resume.</summary>
        Resume = 13,

        /// <summary>Move up selected button.</summary>
        MoveUp = 14,

        /// <summary>Move down selected button.</summary>
        MoveDown = 15,

        /// <summary>Move left selected button.</summary>
        MoveLeft = 16,

        /// <summary>Move right selected button.</summary>
        MoveRight = 17,

        /// <summary>Select button.</summary>
        SelectButton = 18,

        /// <summary>Activate button.</summary>
        ActivateButton = 19,

        /// <summary>Select and activate button.</summary>
        SelectAndActivate = 20,

        /// <summary>Primary audio stream change.</summary>
        PrimaryAudioChange = 21,

        /// <summary>Angle change.</summary>
        AngleChange = 23,

        /// <summary>Pop-up on.</summary>
        PopUpOn = 24,

        /// <summary>Pop-up off.</summary>
        PopUpOff = 25,

        /// <summary>PG/TextST enable/disable.</summary>
        PgEnableDisable = 26,

        /// <summary>PG/TextST stream change.</summary>
        PgChange = 27,

        /// <summary>Secondary video enable/disable.</summary>
        SecondaryVideoEnableDisable = 28,

        /// <summary>Secondary video change.</summary>
        SecondaryVideoChange = 29,

        /// <summary>Secondary audio enable/disable.</summary>
        SecondaryAudioEnableDisable = 30,

        /// <summary>Secondary audio change.</summary>
        SecondaryAudioChange = 31,

        /// <summary>PiP PG/TextST change.</summary>
        PipPgChange = 33,
    }
}
