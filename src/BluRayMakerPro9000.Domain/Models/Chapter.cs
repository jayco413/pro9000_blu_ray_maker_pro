using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// A chapter mark of a title (database table <c>chapter</c>). Times are on the title's program timeline.
    /// </summary>
    public sealed record Chapter
    {
        /// <summary>Gets the chapter id.</summary>
        public required Guid ChapterId { get; init; }

        /// <summary>Gets the owning title.</summary>
        public required Guid TitleId { get; init; }

        /// <summary>Gets the chapter number, from 1.</summary>
        public required int ChapterNumber { get; init; }

        /// <summary>Gets the chapter name shown in chapter menus.</summary>
        public required string ChapterName { get; init; }

        /// <summary>Gets where the chapter starts.</summary>
        public required Timecode Start { get; init; }

        /// <summary>Gets the frame used for the chapter thumbnail, if not the start.</summary>
        public Timecode? Thumbnail { get; init; }

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
