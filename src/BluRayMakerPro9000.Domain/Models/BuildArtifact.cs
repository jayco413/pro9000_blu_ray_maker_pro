namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// A cached stage output keyed by its input fingerprint (database table <c>build_artifact</c>).
    /// </summary>
    public sealed record BuildArtifact
    {
        /// <summary>Gets the artifact id.</summary>
        public required Guid BuildArtifactId { get; init; }

        /// <summary>Gets the owning project.</summary>
        public required Guid ProjectId { get; init; }

        /// <summary>Gets the pipeline stage that produced the artifact.</summary>
        public required string StageName { get; init; }

        /// <summary>Gets the artifact key, unique within the stage.</summary>
        public required string ArtifactKey { get; init; }

        /// <summary>Gets the fingerprint of the stage inputs.</summary>
        public required string InputFingerprint { get; init; }

        /// <summary>Gets the output path.</summary>
        public required string OutputPath { get; init; }

        /// <summary>Gets the output size in bytes.</summary>
        public required long OutputSizeBytes { get; init; }

        /// <summary>Gets the output SHA-256.</summary>
        public string? OutputSha256 { get; init; }

        /// <summary>Gets the tool versions used, as a JSON object.</summary>
        public string ToolVersionsJson { get; init; } = "{}";

        /// <summary>Gets stage details as a JSON object.</summary>
        public string DetailsJson { get; init; } = "{}";

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
