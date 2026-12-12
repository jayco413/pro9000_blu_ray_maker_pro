namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>One HDMV index entry: the movie object it starts and how it is classified.</summary>
    /// <param name="MovieObjectId">0-based movie object id, or <see cref="BdmvFormat.NoObject"/> (FirstPlay/TopMenu only).</param>
    /// <param name="PlaybackType">Movie or interactive.</param>
    /// <param name="Access">Title access bits (ignored for FirstPlay/TopMenu).</param>
    public sealed record IndexEntry(
        ushort MovieObjectId,
        HdmvPlaybackType PlaybackType,
        TitleAccess Access = TitleAccess.Permitted)
    {
        /// <summary>An absent FirstPlay or TopMenu entry.</summary>
        public static IndexEntry Absent { get; } = new(BdmvFormat.NoObject, HdmvPlaybackType.Interactive);
    }
}
