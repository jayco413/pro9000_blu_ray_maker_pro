using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.AppSupport.Services
{
    /// <summary>
    /// A title with what a listing shows about it.
    /// </summary>
    /// <param name="Title">The title.</param>
    /// <param name="Duration">The program duration from its segments, or <c>null</c> when unknown.</param>
    /// <param name="SegmentCount">The number of segments.</param>
    /// <param name="ChapterCount">The number of chapters.</param>
    public sealed record TitleSummary(Title Title, Timecode? Duration, int SegmentCount, int ChapterCount);
}
