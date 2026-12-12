namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>access_type bits of an index title (bdmv-file-formats.md section 1.4).</summary>
    [Flags]
    public enum TitleAccess
    {
        /// <summary>The user may jump to the title (title search).</summary>
        Permitted = 0,

        /// <summary>Title search to this title is prohibited.</summary>
        JumpProhibited = 1,

        /// <summary>The title is hidden from title lists.</summary>
        Hidden = 2,
    }
}
