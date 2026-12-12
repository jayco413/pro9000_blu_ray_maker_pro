namespace BluRayMakerPro9000.Domain.Enums
{
    /// <summary>
    /// How a menu is presented (database <c>menu.menu_kind</c>).
    /// </summary>
    public enum MenuKind
    {
        /// <summary>An always-on full-screen menu (<c>full_screen</c>).</summary>
        FullScreen,

        /// <summary>A pop-up menu over playback (<c>pop_up</c>).</summary>
        PopUp,
    }
}
