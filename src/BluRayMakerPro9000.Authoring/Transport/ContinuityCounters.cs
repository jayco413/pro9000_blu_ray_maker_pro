namespace BluRayMakerPro9000.Authoring.Transport
{
    /// <summary>Per-PID 4-bit continuity counters for one transport stream being written.</summary>
    public sealed class ContinuityCounters
    {
        private readonly Dictionary<ushort, int> _counters = [];

        /// <summary>Returns the counter for the next payload-carrying packet of <paramref name="pid"/> and advances it.</summary>
        public int Next(ushort pid)
        {
            int value = _counters.GetValueOrDefault(pid);
            _counters[pid] = (value + 1) & 0xF;
            return value;
        }

        /// <summary>Returns the counter of the last payload packet (for adaptation-only packets, which repeat it).</summary>
        public int Current(ushort pid)
        {
            return _counters.TryGetValue(pid, out int value) ? (value + 15) & 0xF : 0;
        }
    }
}
