using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// A subtitle (presentation graphics) stream of a title (database table <c>subtitle_track</c>).
    /// </summary>
    public sealed record SubtitleTrack
    {
        /// <summary>Gets the track id.</summary>
        public required Guid SubtitleTrackId { get; init; }

        /// <summary>Gets the owning title.</summary>
        public required Guid TitleId { get; init; }

        /// <summary>Gets the stream order.</summary>
        public required int SortOrder { get; init; }

        /// <summary>Gets the language.</summary>
        public required LanguageCode Language { get; init; }

        /// <summary>Gets the label shown in subtitle menus.</summary>
        public required string TrackLabel { get; init; }

        /// <summary>Gets the subtitle source asset.</summary>
        public required Guid AssetId { get; init; }

        /// <summary>Gets whether this is the default track.</summary>
        public bool IsDefault { get; init; }

        /// <summary>Gets whether the track is forced (foreign-language parts only).</summary>
        public bool IsForced { get; init; }

        /// <summary>Gets whether the track is for the deaf and hard of hearing.</summary>
        public bool IsHearingImpaired { get; init; }

        /// <summary>Gets render settings as a JSON object.</summary>
        public string SettingsJson { get; init; } = "{}";

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
