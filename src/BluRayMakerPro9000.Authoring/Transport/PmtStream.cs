namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>One elementary stream entry of a PMT.</summary>
    /// <param name="StreamType">PMT stream_type (same codes as the BD coding types: 0x1B, 0x81, 0x91...).</param>
    /// <param name="Pid">Elementary PID.</param>
    /// <param name="Descriptors">Raw ES_info descriptors.</param>
    public sealed record PmtStream(byte StreamType, ushort Pid, byte[] Descriptors);
}
