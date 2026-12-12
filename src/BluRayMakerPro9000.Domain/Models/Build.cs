using BluRayMakerPro9000.Domain.Enums;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// One build run of a project (database table <c>build</c>).
    /// </summary>
    public sealed record Build
    {
        /// <summary>Gets the build id.</summary>
        public required Guid BuildId { get; init; }

        /// <summary>Gets the project built.</summary>
        public required Guid ProjectId { get; init; }

        /// <summary>Gets the build state.</summary>
        public BuildStatus BuildStatus { get; init; } = BuildStatus.Running;

        /// <summary>Gets when the build started.</summary>
        public DateTimeOffset StartedDateTime { get; init; }

        /// <summary>Gets when the build finished.</summary>
        public DateTimeOffset? FinishedDateTime { get; init; }

        /// <summary>Gets the machine that ran the build.</summary>
        public required string MachineName { get; init; }

        /// <summary>Gets the fingerprint of the project content built.</summary>
        public required string ProjectFingerprint { get; init; }

        /// <summary>Gets the ISO path.</summary>
        public string? IsoPath { get; init; }

        /// <summary>Gets the ISO size in bytes.</summary>
        public long? IsoSizeBytes { get; init; }

        /// <summary>Gets the ISO SHA-256.</summary>
        public string? IsoSha256 { get; init; }

        /// <summary>Gets the build summary as a JSON object.</summary>
        public string SummaryJson { get; init; } = "{}";

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
