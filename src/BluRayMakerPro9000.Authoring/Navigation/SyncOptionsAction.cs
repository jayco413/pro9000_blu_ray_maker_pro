namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// The hidden auto-action button of an options page: entering the page selects it, its commands mark the stored
    /// choices (a page switch resets every overlap group to its default, the "not chosen" state) and then move the
    /// selection to the chosen option's button. SetButtonPage ends an IG command list in libbluray (hdmv_vm.c
    /// _set_button_page), so the focus commands come last and only the first true one runs.
    /// </summary>
    /// <param name="Options">Every option of the page with its register, value, "chosen" indicator and focus button.</param>
    /// <param name="FallbackFocus">Button to select when no option with a focus button matches.</param>
    public sealed record SyncOptionsAction(IReadOnlyList<OptionState> Options, ushort FallbackFocus) : MenuAction;

    /// <summary>One option of a <see cref="SyncOptionsAction"/>.</summary>
    /// <param name="Register">GPR of the choice.</param>
    /// <param name="Value">Value of the option.</param>
    /// <param name="OnIndicator">"Chosen" indicator button to enable when the register holds the value.</param>
    /// <param name="Focus">Button to select when the register holds the value, or null to leave the focus alone.</param>
    public sealed record OptionState(int Register, uint Value, ushort OnIndicator, ushort? Focus = null);
}
