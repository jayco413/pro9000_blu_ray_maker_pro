using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// One piece of a title's program, in order: a source range, a title card, a still or black
    /// (database table <c>title_segment</c>).
    /// </summary>
    public sealed record TitleSegment
    {
        /// <summary>Gets the segment id.</summary>
        public required Guid TitleSegmentId { get; init; }

        /// <summary>Gets the owning title.</summary>
        public required Guid TitleId { get; init; }

        /// <summary>Gets the position within the title.</summary>
        public required int SortOrder { get; init; }

        /// <summary>Gets what the segment contributes.</summary>
        public SegmentKind SegmentKind { get; init; } = SegmentKind.SourceRange;

        /// <summary>Gets the source asset (required for source ranges and stills).</summary>
        public Guid? AssetId { get; init; }

        /// <summary>Gets where the range starts in the source.</summary>
        public Timecode? SourceStart { get; init; }

        /// <summary>Gets where the range ends in the source (exclusive).</summary>
        public Timecode? SourceEnd { get; init; }

        /// <summary>Gets the explicit duration (title cards, stills, black, or a source range without an end).</summary>
        public Timecode? Duration { get; init; }

        /// <summary>Gets segment settings as a JSON object.</summary>
        public string SettingsJson { get; init; } = "{}";

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }

        /// <summary>
        /// Gets the segment's length on the program timeline: the explicit duration, else end minus start of a source
        /// range, else <c>null</c> (unknown until the source is probed).
        /// </summary>
        public Timecode? EffectiveDuration
        {
            get
            {
                if (Duration is Timecode duration)
                {
                    return duration;
                }

                if (SourceEnd is Timecode end && end > (SourceStart ?? Timecode.Zero))
                {
                    return end - (SourceStart ?? Timecode.Zero);
                }

                return null;
            }
        }
    }
}
