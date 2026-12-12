namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// One page of a menu (database table <c>menu_page</c>).
    /// </summary>
    public sealed record MenuPage
    {
        /// <summary>Gets the page id.</summary>
        public required Guid MenuPageId { get; init; }

        /// <summary>Gets the owning menu.</summary>
        public required Guid MenuId { get; init; }

        /// <summary>Gets the page number (0 to 254).</summary>
        public required int PageNumber { get; init; }

        /// <summary>Gets the page name.</summary>
        public required string PageName { get; init; }

        /// <summary>Gets a page-specific background asset.</summary>
        public Guid? BackgroundAssetId { get; init; }

        /// <summary>Gets the button selected when the page opens.</summary>
        public Guid? DefaultElementId { get; init; }

        /// <summary>Gets page settings as a JSON object.</summary>
        public string SettingsJson { get; init; } = "{}";

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
