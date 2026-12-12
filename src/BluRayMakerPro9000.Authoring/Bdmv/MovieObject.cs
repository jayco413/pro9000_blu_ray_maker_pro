using BluRayMakerPro9000.Authoring.Navigation;

namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>One movie object of MovieObject.bdmv (bdmv-file-formats.md section 2).</summary>
    /// <param name="ResumeIntention">1 = a Menu Call during PlayPL suspends this object so Resume can return.</param>
    /// <param name="MenuCallMask">True prohibits the Menu Call UO while this object runs.</param>
    /// <param name="TitleSearchMask">True prohibits the Title Search UO while this object runs.</param>
    /// <param name="Commands">Navigation commands; must end in a loop or jump unless stopping is intended.</param>
    public sealed record MovieObject(
        bool ResumeIntention,
        bool MenuCallMask,
        bool TitleSearchMask,
        IReadOnlyList<HdmvCommand> Commands);
}
