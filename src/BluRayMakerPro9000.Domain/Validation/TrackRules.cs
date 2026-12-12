using System.Globalization;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// Rules for a title's audio and subtitle tracks: unique stream order, at most one default, within the
    /// Blu-ray stream limits, no duplicate language/label pairs.
    /// </summary>
    public static class TrackRules
    {
        /// <summary>Checks a title's audio tracks.</summary>
        public static IReadOnlyList<ValidationIssue> CheckAudio(Title title, IReadOnlyList<AudioTrack> tracks)
        {
            ArgumentNullException.ThrowIfNull(title);
            ArgumentNullException.ThrowIfNull(tracks);
            return Check(
                title,
                "audio",
                [.. tracks.Select(track => new TrackFacts(track.SortOrder, track.Language.Value, track.TrackLabel, track.IsDefault))],
                DomainLimits.MaximumAudioTracksPerTitle);
        }

        /// <summary>Checks a title's subtitle tracks.</summary>
        public static IReadOnlyList<ValidationIssue> CheckSubtitles(Title title, IReadOnlyList<SubtitleTrack> tracks)
        {
            ArgumentNullException.ThrowIfNull(title);
            ArgumentNullException.ThrowIfNull(tracks);
            return Check(
                title,
                "subtitle",
                [.. tracks.Select(track => new TrackFacts(track.SortOrder, track.Language.Value, track.TrackLabel, track.IsDefault))],
                DomainLimits.MaximumSubtitleTracksPerTitle);
        }

        private static List<ValidationIssue> Check(Title title, string kind, IReadOnlyList<TrackFacts> tracks, int limit)
        {
            List<ValidationIssue> issues = [];
            string path = IssuePath.Of(title);
            if (tracks.Count > limit)
            {
                issues.Add(ValidationIssue.Error(
                    $"{kind}.too-many",
                    path,
                    string.Create(CultureInfo.InvariantCulture, $"{tracks.Count} {kind} tracks; Blu-ray allows at most {limit}.")));
            }

            foreach (IGrouping<int, TrackFacts> group in tracks.GroupBy(track => track.SortOrder).Where(group => group.Count() > 1))
            {
                issues.Add(ValidationIssue.Error(
                    $"{kind}.duplicate-order",
                    path,
                    string.Create(CultureInfo.InvariantCulture, $"{group.Count()} {kind} tracks share stream order {group.Key}.")));
            }

            foreach (IGrouping<string, TrackFacts> group in tracks
                .GroupBy(track => $"{track.Language}|{track.Label.Trim().ToUpperInvariant()}")
                .Where(group => group.Count() > 1))
            {
                TrackFacts first = group.First();
                issues.Add(ValidationIssue.Error(
                    $"{kind}.duplicate-language-label",
                    path,
                    $"{group.Count()} {kind} tracks are '{first.Label}' in '{first.Language}'; viewers could not tell them apart."));
            }

            int defaults = tracks.Count(track => track.IsDefault);
            if (defaults > 1)
            {
                issues.Add(ValidationIssue.Error(
                    $"{kind}.several-defaults",
                    path,
                    string.Create(CultureInfo.InvariantCulture, $"{defaults} {kind} tracks are marked default; at most one may be.")));
            }

            return issues;
        }

        private sealed record TrackFacts(int SortOrder, string Language, string Label, bool IsDefault);
    }
}
