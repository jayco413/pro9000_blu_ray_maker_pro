using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>One IG button (interactive-graphics.md section 3.4; libbluray <c>ig_decode.c</c> <c>_decode_button</c>).</summary>
    /// <param name="Id">button_id, unique within the ICS (PSR10 holds it when selected).</param>
    /// <param name="X">Left edge on the IG plane.</param>
    /// <param name="Y">Top edge on the IG plane.</param>
    /// <param name="UpButtonId">Neighbour for the Up key (own id to ignore the key).</param>
    /// <param name="DownButtonId">Neighbour for the Down key.</param>
    /// <param name="LeftButtonId">Neighbour for the Left key.</param>
    /// <param name="RightButtonId">Neighbour for the Right key.</param>
    /// <param name="Normal">Normal-state objects.</param>
    /// <param name="Selected">Selected-state objects.</param>
    /// <param name="Activated">Activated-state objects (the repeat flag is not stored for this state).</param>
    /// <param name="Commands">Navigation commands run on activation (no PlayPL: libbluray rejects it in buttons).</param>
    /// <param name="SelectedSoundId">sound.bdmv id played on selection, 0xFF for none.</param>
    /// <param name="ActivatedSoundId">sound.bdmv id played on activation, 0xFF for none.</param>
    /// <param name="NumericSelectValue">Digit key that selects the button, 0xFFFF for none.</param>
    /// <param name="AutoAction">Activate as soon as selected.</param>
    public sealed record IgButton(
        ushort Id,
        ushort X,
        ushort Y,
        ushort UpButtonId,
        ushort DownButtonId,
        ushort LeftButtonId,
        ushort RightButtonId,
        ButtonStateObjects Normal,
        ButtonStateObjects Selected,
        ButtonStateObjects Activated,
        IReadOnlyList<HdmvCommand> Commands,
        byte SelectedSoundId = 0xFF,
        byte ActivatedSoundId = 0xFF,
        ushort NumericSelectValue = 0xFFFF,
        bool AutoAction = false);
}
