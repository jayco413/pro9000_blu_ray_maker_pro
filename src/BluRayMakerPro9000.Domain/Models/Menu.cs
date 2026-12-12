using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// An interactive menu (database table <c>menu</c>), made of pages.
    /// </summary>
    public sealed record Menu
    {
        /// <summary>Gets the menu id.</summary>
        public required Guid MenuId { get; init; }

        /// <summary>Gets the owning project.</summary>
        public required Guid ProjectId { get; init; }

        /// <summary>Gets the menu name, unique within the project.</summary>
        public required string MenuName { get; init; }

        /// <summary>Gets how the menu is presented.</summary>
        public MenuKind MenuKind { get; init; } = MenuKind.FullScreen;

        /// <summary>Gets the background video or image asset.</summary>
        public Guid? BackgroundAssetId { get; init; }

        /// <summary>Gets the menu music asset.</summary>
        public Guid? MusicAssetId { get; init; }

        /// <summary>Gets the loop length of the menu background.</summary>
        public Timecode? LoopDuration { get; init; }

        /// <summary>Gets menu settings as a JSON object.</summary>
        public string SettingsJson { get; init; } = "{}";

        /// <summary>Gets the optimistic-concurrency version.</summary>
        public int RowVersion { get; init; } = 1;

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
