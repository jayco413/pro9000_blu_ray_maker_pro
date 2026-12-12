namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>PlayItem connection_condition (bdmv-file-formats.md section 3.4).</summary>
    public enum ConnectionCondition
    {
        /// <summary>Non-seamless (always used for the first PlayItem).</summary>
        NonSeamless = 1,

        /// <summary>Seamless with a clean break.</summary>
        SeamlessCleanBreak = 5,

        /// <summary>Seamless.</summary>
        Seamless = 6,
    }
}
