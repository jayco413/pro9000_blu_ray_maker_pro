namespace BluRayMakerPro9000.Domain.Enums
{
    /// <summary>
    /// What a title segment contributes to the program (database <c>title_segment.segment_kind</c>).
    /// </summary>
    public enum SegmentKind
    {
        /// <summary>A range of a source asset (<c>source_range</c>).</summary>
        SourceRange,

        /// <summary>A generated title card (<c>title_card</c>).</summary>
        TitleCard,

        /// <summary>A still image held for a duration (<c>still</c>).</summary>
        Still,

        /// <summary>Black frames (<c>black</c>).</summary>
        Black,
    }
}
