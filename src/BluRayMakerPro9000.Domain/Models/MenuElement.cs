using BluRayMakerPro9000.Domain.Enums;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// A button, text or image on a menu page (database table <c>menu_element</c>). Geometry is in pixels of the
    /// 1920x1080 graphics plane.
    /// </summary>
    public sealed record MenuElement
    {
        /// <summary>Gets the element id.</summary>
        public required Guid MenuElementId { get; init; }

        /// <summary>Gets the owning page.</summary>
        public required Guid MenuPageId { get; init; }

        /// <summary>Gets what the element is.</summary>
        public required MenuElementKind ElementKind { get; init; }

        /// <summary>Gets the element name, unique within the page.</summary>
        public required string ElementName { get; init; }

        /// <summary>Gets the left edge.</summary>
        public required int X { get; init; }

        /// <summary>Gets the top edge.</summary>
        public required int Y { get; init; }

        /// <summary>Gets the width.</summary>
        public required int Width { get; init; }

        /// <summary>Gets the height.</summary>
        public required int Height { get; init; }

        /// <summary>Gets the stacking order.</summary>
        public int ZOrder { get; init; }

        /// <summary>Gets the label text.</summary>
        public string? LabelText { get; init; }

        /// <summary>Gets the style as a JSON object.</summary>
        public string StyleJson { get; init; } = "{}";

        /// <summary>Gets the art for the normal state.</summary>
        public Guid? NormalAssetId { get; init; }

        /// <summary>Gets the art for the selected state.</summary>
        public Guid? SelectedAssetId { get; init; }

        /// <summary>Gets the art for the activated state.</summary>
        public Guid? ActivatedAssetId { get; init; }

        /// <summary>Gets the button reached with the up arrow.</summary>
        public Guid? UpElementId { get; init; }

        /// <summary>Gets the button reached with the down arrow.</summary>
        public Guid? DownElementId { get; init; }

        /// <summary>Gets the button reached with the left arrow.</summary>
        public Guid? LeftElementId { get; init; }

        /// <summary>Gets the button reached with the right arrow.</summary>
        public Guid? RightElementId { get; init; }

        /// <summary>Gets the navigation action as JSON (required for buttons).</summary>
        public string? ActionJson { get; init; }

        /// <summary>Gets whether the action runs as soon as the button is selected.</summary>
        public bool IsAutoAction { get; init; }

        /// <summary>Gets the audit columns, or <c>null</c> when not yet stored.</summary>
        public AuditInfo? Audit { get; init; }
    }
}
