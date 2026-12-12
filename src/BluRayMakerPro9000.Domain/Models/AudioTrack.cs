using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// An audio stream of a title (database table <c>audio_track</c>).
    /// </summary>
    public sealed record AudioTrack
    {
        /// <summary>Gets the track id.</summary>
        public required Guid AudioTrackId { get; init; }

        /// <summary>Gets the owning title.</summary>
        public required Guid TitleId { get; init; }

        /// <summary>Gets the stream order (stream 1 is the lowest).</summary>
        public required int SortOrder { get; init; }

        /// <summary>Gets the language.</summary>
        public required LanguageCode Language { get; init; }

        /// <summary>Gets the label shown in audio menus.</summary>
        public required string TrackLabel { get; init; }

        /// <summary>Gets the source asset, if separate from the video source.</summary>
        public Guid? AssetId { get; init; }

        /// <summary>Gets the sync offset in milliseconds (may be negative).</summary>
        public long OffsetMilliseconds { get; init; }

        /// <summary>Gets whether this is a commentary track.</summary>
        public bool IsCommentary { get; init; }

        /// <summary>Gets whether this is the default track.</summary>
        public bool IsDefault { get; init; }

        /// <summary>Gets encode settings as a JSON object.</summary>
        public string SettingsJson { get; init; } = "{}";

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
