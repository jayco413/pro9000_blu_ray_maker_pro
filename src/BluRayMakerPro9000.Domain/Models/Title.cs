using BluRayMakerPro9000.Domain.Enums;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// A playable title (feature, supplement, trailer or gallery) of a project (database table <c>title</c>).
    /// </summary>
    public sealed record Title
    {
        /// <summary>Gets the title id.</summary>
        public required Guid TitleId { get; init; }

        /// <summary>Gets the owning project.</summary>
        public required Guid ProjectId { get; init; }

        /// <summary>Gets what the title is.</summary>
        public required TitleKind TitleKind { get; init; }

        /// <summary>Gets the production number (for example <c>01</c>), when the title is a numbered production.</summary>
        public string? ProductionNumber { get; init; }

        /// <summary>Gets the name shown in menus and tools.</summary>
        public required string DisplayName { get; init; }

        /// <summary>Gets the release year.</summary>
        public int? ReleaseYear { get; init; }

        /// <summary>Gets the position among the project's titles.</summary>
        public required int SortOrder { get; init; }

        /// <summary>Gets the encode profile, if any.</summary>
        public Guid? EncodeProfileId { get; init; }

        /// <summary>Gets the weight of this title when the capacity budget shares out bitrate (positive).</summary>
        public decimal PriorityWeight { get; init; } = 1.0m;

        /// <summary>Gets the action taken when the title ends, as navigation-action JSON.</summary>
        public string EndActionJson { get; init; } = "{\"kind\":\"return_to_menu\"}";

        /// <summary>Gets whether the title is part of "play all".</summary>
        public bool IsInPlayAll { get; init; }

        /// <summary>Gets free-form notes.</summary>
        public string? Notes { get; init; }

        /// <summary>Gets the optimistic-concurrency version.</summary>
        public int RowVersion { get; init; } = 1;

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
