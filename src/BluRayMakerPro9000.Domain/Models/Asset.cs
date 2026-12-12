using BluRayMakerPro9000.Domain.Enums;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// A media reference (path and fingerprint of a read-only source) or a small inline design asset
    /// (database table <c>asset</c>). Film media bytes are never stored.
    /// </summary>
    public sealed record Asset
    {
        /// <summary>Gets the asset id.</summary>
        public required Guid AssetId { get; init; }

        /// <summary>Gets the owning project.</summary>
        public required Guid ProjectId { get; init; }

        /// <summary>Gets what the asset is.</summary>
        public required AssetKind AssetKind { get; init; }

        /// <summary>Gets the name shown in the tools.</summary>
        public required string DisplayName { get; init; }

        /// <summary>Gets the source file path, or <c>null</c> for an inline asset.</summary>
        public string? SourcePath { get; init; }

        /// <summary>Gets whether the source is a read-only archival original.</summary>
        public bool IsReadOnlySource { get; init; } = true;

        /// <summary>Gets the source size in bytes, when known.</summary>
        public long? SizeBytes { get; init; }

        /// <summary>Gets the source's last write time, when known.</summary>
        public DateTimeOffset? LastWriteDateTime { get; init; }

        /// <summary>Gets the quick fingerprint hash (first and last 16 MiB), when computed.</summary>
        public string? QuickHash { get; init; }

        /// <summary>Gets the full SHA-256 of the source, when computed.</summary>
        public string? FullSha256 { get; init; }

        /// <summary>Gets the ffprobe result as JSON, when probed.</summary>
        public string? ProbeJson { get; init; }

        /// <summary>Gets when the source was probed.</summary>
        public DateTimeOffset? ProbeDateTime { get; init; }

        /// <summary>Gets the inline content (at most 16 MiB), or <c>null</c> for a path reference.</summary>
        public byte[]? Content { get; init; }

        /// <summary>Gets the MIME type of the inline content.</summary>
        public string? ContentType { get; init; }

        /// <summary>Gets the rights clearance.</summary>
        public RightsStatus RightsStatus { get; init; } = RightsStatus.Unknown;

        /// <summary>Gets a note on the rights.</summary>
        public string? RightsNote { get; init; }

        /// <summary>Gets free-form notes.</summary>
        public string? Notes { get; init; }

        /// <summary>Gets the optimistic-concurrency version.</summary>
        public int RowVersion { get; init; } = 1;

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
