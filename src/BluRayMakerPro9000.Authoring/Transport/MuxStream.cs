namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>The queue of one PID during scheduling.</summary>
    internal sealed class MuxStream
    {
        /// <summary>Creates a stream queue.</summary>
        public MuxStream(ushort pid, IReadOnlyList<MuxPes> queue, long packetSpacing)
        {
            Pid = pid;
            Queue = queue;
            PacketSpacing = packetSpacing;
        }

        /// <summary>Gets the PID.</summary>
        public ushort Pid { get; }

        /// <summary>Gets the PES packets in order.</summary>
        public IReadOnlyList<MuxPes> Queue { get; }

        /// <summary>Gets the minimum spacing between packets of this PID, 27 MHz (0 = only the mux rate limits).</summary>
        public long PacketSpacing { get; }

        /// <summary>Gets or sets the index of the PES being sent.</summary>
        public int Index { get; set; }

        /// <summary>Gets or sets the arrival time of the last packet sent, 27 MHz.</summary>
        public long LastPacketTime { get; set; } = long.MinValue / 2;

        /// <summary>Gets the PES being sent, or null when the queue is drained.</summary>
        public MuxPes? Current => Index < Queue.Count ? Queue[Index] : null;
    }
}
