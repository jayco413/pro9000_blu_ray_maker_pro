using System.Globalization;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// Rules for a title's chapters: numbered 1..n without gaps, strictly increasing start times, every time inside the
    /// title's duration, and within the Blu-ray limit of marks per playlist.
    /// </summary>
    public static class ChapterRules
    {
        /// <summary>Checks the chapters of one title.</summary>
        /// <param name="title">The title.</param>
        /// <param name="chapters">The title's chapters, in any order.</param>
        /// <param name="duration">The title's program duration, or <c>null</c> when unknown.</param>
        public static IReadOnlyList<ValidationIssue> Check(Title title, IReadOnlyList<Chapter> chapters, Timecode? duration)
        {
            ArgumentNullException.ThrowIfNull(title);
            ArgumentNullException.ThrowIfNull(chapters);
            List<ValidationIssue> issues = [];
            if (chapters.Count == 0)
            {
                if (title.TitleKind == Enums.TitleKind.Feature)
                {
                    issues.Add(ValidationIssue.Warning(
                        "chapter.none", IssuePath.Of(title), "the feature has no chapters; every feature needs chapters."));
                }

                return issues;
            }

            if (chapters.Count > DomainLimits.MaximumChaptersPerTitle)
            {
                issues.Add(ValidationIssue.Error(
                    "chapter.too-many",
                    IssuePath.Of(title),
                    string.Create(CultureInfo.InvariantCulture, $"{chapters.Count} chapters; a Blu-ray playlist holds at most {DomainLimits.MaximumChaptersPerTitle}.")));
            }

            List<Chapter> ordered = [.. chapters.OrderBy(chapter => chapter.ChapterNumber)];
            foreach (IGrouping<int, Chapter> duplicate in ordered.GroupBy(chapter => chapter.ChapterNumber).Where(group => group.Count() > 1))
            {
                issues.Add(ValidationIssue.Error(
                    "chapter.duplicate-number",
                    IssuePath.Of(title, duplicate.First()),
                    "two chapters share this number."));
            }

            for (int i = 0; i < ordered.Count; i++)
            {
                Chapter chapter = ordered[i];
                if (chapter.ChapterNumber != i + 1 && ordered.Count(c => c.ChapterNumber == chapter.ChapterNumber) == 1)
                {
                    issues.Add(ValidationIssue.Error(
                        "chapter.number-gap",
                        IssuePath.Of(title, chapter),
                        string.Create(CultureInfo.InvariantCulture, $"chapters must be numbered 1..{ordered.Count} without gaps; expected {i + 1}.")));
                }

                if (i > 0 && chapter.Start <= ordered[i - 1].Start && chapter.ChapterNumber != ordered[i - 1].ChapterNumber)
                {
                    issues.Add(ValidationIssue.Error(
                        "chapter.not-increasing",
                        IssuePath.Of(title, chapter),
                        $"starts at {chapter.Start}, not after chapter {ordered[i - 1].ChapterNumber} ({ordered[i - 1].Start})."));
                }

                CheckInsideDuration(title, chapter, duration, issues);
            }

            if (ordered[0].Start != Timecode.Zero)
            {
                issues.Add(ValidationIssue.Warning(
                    "chapter.first-not-at-zero",
                    IssuePath.Of(title, ordered[0]),
                    $"the first chapter starts at {ordered[0].Start}; players expect a chapter at 00:00:00.000."));
            }

            if (duration is null)
            {
                issues.Add(ValidationIssue.Warning(
                    "chapter.duration-unknown",
                    IssuePath.Of(title),
                    "the title's duration is unknown (a segment has no end), so chapter times were not checked against it."));
            }

            return issues;
        }

        private static void CheckInsideDuration(Title title, Chapter chapter, Timecode? duration, List<ValidationIssue> issues)
        {
            if (duration is not Timecode length)
            {
                return;
            }

            if (chapter.Start >= length)
            {
                issues.Add(ValidationIssue.Error(
                    "chapter.outside-duration",
                    IssuePath.Of(title, chapter),
                    $"starts at {chapter.Start}, at or after the end of the title ({length})."));
            }

            if (chapter.Thumbnail is Timecode thumbnail && thumbnail >= length)
            {
                issues.Add(ValidationIssue.Error(
                    "chapter.thumbnail-outside-duration",
                    IssuePath.Of(title, chapter),
                    $"thumbnail at {thumbnail} is at or after the end of the title ({length})."));
            }
        }
    }
}
