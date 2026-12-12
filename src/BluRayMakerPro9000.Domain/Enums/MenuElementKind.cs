namespace BluRayMakerPro9000.Domain.Enums
{
    /// <summary>
    /// What a menu element is (database <c>menu_element.element_kind</c>).
    /// </summary>
    public enum MenuElementKind
    {
        /// <summary>A selectable button with an action (<c>button</c>).</summary>
        Button,

        /// <summary>Static text (<c>text</c>).</summary>
        Text,

        /// <summary>A static image (<c>image</c>).</summary>
        Image,
    }
}
