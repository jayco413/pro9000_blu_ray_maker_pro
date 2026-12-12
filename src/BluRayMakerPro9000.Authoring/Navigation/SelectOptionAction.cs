namespace BluRayMakerPro9000.Authoring.Navigation
{
    /// <summary>
    /// A radio option (an audio or subtitle choice): stores <paramref name="Value"/> in <paramref name="Register"/> and
    /// switches the page's state indicators, enabling <paramref name="OnIndicator"/> (the "chosen" button of this
    /// option's indicator group) and <paramref name="OffIndicators"/> (the "not chosen" buttons of the other options).
    /// The option button itself stays selected. EnableButton acts on the current page only (graphics_controller.c
    /// _enable_button), so the indicators must be on the option's page.
    /// </summary>
    /// <param name="Register">GPR that holds the choice.</param>
    /// <param name="Value">Value of this option.</param>
    /// <param name="OnIndicator">Button to enable to mark this option chosen.</param>
    /// <param name="OffIndicators">Buttons to enable to mark every other option not chosen.</param>
    public sealed record SelectOptionAction(int Register, uint Value, ushort OnIndicator, IReadOnlyList<ushort> OffIndicators)
        : MenuAction;
}
