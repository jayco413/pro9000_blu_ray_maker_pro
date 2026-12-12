namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// Named video and audio encode settings shared by titles of one class (database table <c>encode_profile</c>).
    /// </summary>
    public sealed record EncodeProfile
    {
        /// <summary>Gets the profile id.</summary>
        public required Guid EncodeProfileId { get; init; }

        /// <summary>Gets the owning project.</summary>
        public required Guid ProjectId { get; init; }

        /// <summary>Gets the profile name, unique within the project.</summary>
        public required string ProfileName { get; init; }

        /// <summary>Gets the video settings as a JSON object.</summary>
        public string VideoSettingsJson { get; init; } = "{}";

        /// <summary>Gets the audio settings as a JSON object.</summary>
        public string AudioSettingsJson { get; init; } = "{}";

        /// <summary>Gets the optimistic-concurrency version.</summary>
        public int RowVersion { get; init; } = 1;

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
