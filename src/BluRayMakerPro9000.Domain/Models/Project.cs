using BluRayMakerPro9000.Domain.Enums;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// A disc project: the root of everything that describes one Blu-ray release (database table <c>project</c>).
    /// </summary>
    public sealed record Project
    {
        /// <summary>Gets the project id.</summary>
        public required Guid ProjectId { get; init; }

        /// <summary>Gets the stable command-line name (see <see cref="Values.ProjectSlug"/>).</summary>
        public required string Slug { get; init; }

        /// <summary>Gets the name shown in the tools.</summary>
        public required string DisplayName { get; init; }

        /// <summary>Gets the disc title written to the disc metadata.</summary>
        public required string DiscTitle { get; init; }

        /// <summary>Gets the disc capacity in bytes (BD-25 by default).</summary>
        public long DiscCapacityBytes { get; init; } = DomainLimits.Bd25CapacityBytes;

        /// <summary>Gets the bytes held back from the capacity as a safety margin.</summary>
        public long SafetyMarginBytes { get; init; }

        /// <summary>Gets the video system.</summary>
        public VideoSystem VideoSystem { get; init; } = VideoSystem.Ntsc;

        /// <summary>Gets whether the disc is region-free.</summary>
        public bool IsRegionFree { get; init; } = true;

        /// <summary>Gets the menu shown at first play, if any.</summary>
        public Guid? FirstPlayMenuId { get; init; }

        /// <summary>Gets the top menu, if any.</summary>
        public Guid? TopMenuId { get; init; }

        /// <summary>Gets the media workspace folder for this project's encodes and staging.</summary>
        public string? MediaWorkspacePath { get; init; }

        /// <summary>Gets free-form project settings as a JSON object.</summary>
        public string SettingsJson { get; init; } = "{}";

        /// <summary>Gets the optimistic-concurrency version (incremented by the database on every update).</summary>
        public int RowVersion { get; init; } = 1;

        /// <summary>Gets whether the project is archived.</summary>
        public bool IsArchived { get; init; }

        /// <summary>Gets the audit columns, or <c>null</c> for a project not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
