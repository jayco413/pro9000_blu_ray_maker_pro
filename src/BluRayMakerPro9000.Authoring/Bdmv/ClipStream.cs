namespace BluRayMakerPro9000.Authoring.Bdmv
{
    /// <summary>One elementary stream listed in a CLPI ProgramInfo.</summary>
    /// <param name="Pid">Transport stream PID.</param>
    /// <param name="Attributes">Coding type and attributes.</param>
    public sealed record ClipStream(ushort Pid, StreamAttributes Attributes);
}
