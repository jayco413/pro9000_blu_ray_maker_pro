namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// The hidden auto-action button on page 0 of a menu whose clip loops. A new pass of the clip delivers a new IG
    /// display set and the player shows page 0 again (libbluray GC_CTRL_INIT_MENU always selects page 0), so the
    /// menu object, when <see cref="NavigationRegisters.ResumePage"/> is not 0, preselects this button before PlayPL;
    /// its commands switch to the stored page and button: SetButtonPage(button r8, page r7). A menu with this button
    /// gets page tracking: every page-change button stores its target page and button, and every button that leaves
    /// the menu clears the stored page. Place it last on page 0 so the "first valid button" fallback never picks it.
    /// </summary>
    public sealed record RestorePageAction : MenuAction;
}
