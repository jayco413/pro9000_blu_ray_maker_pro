namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>The output of one scheduling pass of <see cref="MenuClipMuxer"/>.</summary>
    /// <param name="Packets">Transport packets in order with their 27 MHz arrival clock.</param>
    /// <param name="MinimumMarginTicks">Smallest (deadline - arrival end) over all PES, 90 kHz; negative means a miss.</param>
    internal sealed record ScheduleResult(IReadOnlyList<(long Clock, byte[] Packet)> Packets, long MinimumMarginTicks);
}
