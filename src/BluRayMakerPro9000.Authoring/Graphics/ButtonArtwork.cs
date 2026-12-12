namespace BluRayMakerPro9000.Authoring.Graphics
{
    /// <summary>The artwork, position and neighbours of one menu button (all three states the same size).</summary>
    /// <param name="ButtonId">button_id (unique per disc; matches the navigation definition).</param>
    /// <param name="X">Left edge on the IG plane.</param>
    /// <param name="Y">Top edge on the IG plane.</param>
    /// <param name="Normal">Normal-state image.</param>
    /// <param name="Selected">Selected (highlighted) image.</param>
    /// <param name="Activated">Activated (pressed) image.</param>
    /// <param name="Up">Neighbour for Up (own id to ignore).</param>
    /// <param name="Down">Neighbour for Down.</param>
    /// <param name="Left">Neighbour for Left.</param>
    /// <param name="Right">Neighbour for Right.</param>
    /// <param name="SelectedSoundId">sound.bdmv id on selection, 0xFF for none.</param>
    /// <param name="ActivatedSoundId">sound.bdmv id on activation, 0xFF for none.</param>
    /// <param name="AutoAction">Activate on selection.</param>
    /// <param name="GroupId">
    /// Buttons of one page with the same group id share a button overlap group (one of them enabled at a time, switched
    /// with EnableButton); null puts the button in a group of its own.
    /// </param>
    /// <param name="GroupDefault">This button is its group's default valid button (else the group's first button).</param>
    public sealed record ButtonArtwork(
        ushort ButtonId,
        ushort X,
        ushort Y,
        RgbaImage Normal,
        RgbaImage Selected,
        RgbaImage Activated,
        ushort Up,
        ushort Down,
        ushort Left,
        ushort Right,
        byte SelectedSoundId = 0xFF,
        byte ActivatedSoundId = 0xFF,
        bool AutoAction = false,
        int? GroupId = null,
        bool GroupDefault = false);
}
