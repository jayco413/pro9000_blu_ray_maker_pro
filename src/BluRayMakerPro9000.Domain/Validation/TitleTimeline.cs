using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// Derives a title's program duration from its segments.
    /// </summary>
    public static class TitleTimeline
    {
        /// <summary>
        /// Returns the sum of the segments' effective durations, or <c>null</c> when the title has no segments or any
        /// segment's length is unknown (a source range without an end, before probing).
        /// </summary>
        public static Timecode? GetDuration(IEnumerable<TitleSegment> segments)
        {
            ArgumentNullException.ThrowIfNull(segments);
            Timecode total = Timecode.Zero;
            bool any = false;
            foreach (TitleSegment segment in segments)
            {
                if (segment.EffectiveDuration is not Timecode duration)
                {
                    return null;
                }

                total += duration;
                any = true;
            }

            return any ? total : null;
        }
    }
}
