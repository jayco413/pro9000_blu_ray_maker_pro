using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.AppSupport.Services
{
    /// <summary>
    /// A title to add, optionally with its first source-range segment.
    /// </summary>
    public sealed record NewTitleRequest
    {
        /// <summary>Gets the display name.</summary>
        public required string DisplayName { get; init; }

        /// <summary>Gets the title kind.</summary>
        public TitleKind TitleKind { get; init; } = TitleKind.Feature;

        /// <summary>Gets the production number.</summary>
        public string? ProductionNumber { get; init; }

        /// <summary>Gets the release year.</summary>
        public int? ReleaseYear { get; init; }

        /// <summary>Gets the sort order, or <c>null</c> to append after the last title.</summary>
        public int? SortOrder { get; init; }

        /// <summary>Gets the source asset (id, source path or display name), or <c>null</c> for no segment yet.</summary>
        public string? Asset { get; init; }

        /// <summary>Gets where the source range starts.</summary>
        public Timecode? SourceStart { get; init; }

        /// <summary>Gets where the source range ends (exclusive); without it the duration is unknown until probing.</summary>
        public Timecode? SourceEnd { get; init; }
    }
}
