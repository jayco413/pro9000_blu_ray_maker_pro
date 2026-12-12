namespace BluRayMakerPro9000.Domain.Enums
{
    /// <summary>
    /// What a title is (database <c>title.title_kind</c>).
    /// </summary>
    public enum TitleKind
    {
        /// <summary>A feature film (<c>feature</c>).</summary>
        Feature,

        /// <summary>A supplement such as a featurette (<c>supplement</c>).</summary>
        Supplement,

        /// <summary>A trailer (<c>trailer</c>).</summary>
        Trailer,

        /// <summary>A still gallery (<c>gallery</c>).</summary>
        Gallery,
    }
}
