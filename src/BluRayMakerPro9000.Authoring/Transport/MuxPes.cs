namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>One PES packet waiting to be scheduled, already split into transport packets.</summary>
    internal sealed class MuxPes
    {
        /// <summary>Creates a pending PES.</summary>
        public MuxPes(IReadOnlyList<byte[]> packets, long deadline, long earliest, long pts, bool isRandomAccess, int accessUnitBytes)
        {
            Packets = packets;
            Deadline = deadline;
            Earliest = earliest;
            Pts = pts;
            IsRandomAccess = isRandomAccess;
            AccessUnitBytes = accessUnitBytes;
        }

        /// <summary>Gets the transport packets.</summary>
        public IReadOnlyList<byte[]> Packets { get; }

        /// <summary>Gets the time (90 kHz) by which the whole PES must have arrived (its DTS).</summary>
        public long Deadline { get; }

        /// <summary>Gets the earliest arrival time, 27 MHz.</summary>
        public long Earliest { get; }

        /// <summary>Gets the PTS (90 kHz).</summary>
        public long Pts { get; }

        /// <summary>Gets whether this PES starts a random-access picture (EP_map entry).</summary>
        public bool IsRandomAccess { get; }

        /// <summary>Gets the size of the access unit carried.</summary>
        public int AccessUnitBytes { get; }

        /// <summary>Gets or sets the index of the next packet to send.</summary>
        public int NextPacket { get; set; }

        /// <summary>Gets or sets the SPN of the first packet once sent.</summary>
        public int FirstSpn { get; set; } = -1;

        /// <summary>Gets or sets the arrival time (27 MHz) of the last packet once sent.</summary>
        public long LastArrival { get; set; }
    }
}
