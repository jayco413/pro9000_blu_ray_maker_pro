namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>PlayListMark mark_type (bdmv-file-formats.md section 3.6).</summary>
    public enum MarkType
    {
        /// <summary>Entry mark: a chapter.</summary>
        Entry = 1,

        /// <summary>Link point: only a LinkMK target.</summary>
        LinkPoint = 2,
    }
}
