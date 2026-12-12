using BluRayMakerPro9000.Domain.Enums;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// The recorded outcome of one validation check of a build (database table <c>validation_result</c>).
    /// </summary>
    public sealed record ValidationResult
    {
        /// <summary>Gets the result id.</summary>
        public required Guid ValidationResultId { get; init; }

        /// <summary>Gets the build checked.</summary>
        public required Guid BuildId { get; init; }

        /// <summary>Gets the check name.</summary>
        public required string CheckName { get; init; }

        /// <summary>Gets the outcome.</summary>
        public required CheckStatus CheckStatus { get; init; }

        /// <summary>Gets a human-readable detail.</summary>
        public string? Detail { get; init; }

        /// <summary>Gets the evidence as a JSON object.</summary>
        public string EvidenceJson { get; init; } = "{}";

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
