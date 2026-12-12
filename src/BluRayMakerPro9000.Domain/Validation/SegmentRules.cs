using System.Globalization;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// Rules for a title's segments: unique order, a source for source ranges and stills, and a length for every
    /// generated segment.
    /// </summary>
    public static class SegmentRules
    {
        /// <summary>Checks the segments of one title.</summary>
        /// <param name="title">The title.</param>
        /// <param name="segments">The title's segments.</param>
        /// <param name="assetIds">The ids of the project's assets.</param>
        public static IReadOnlyList<ValidationIssue> Check(Title title, IReadOnlyList<TitleSegment> segments, IReadOnlySet<Guid> assetIds)
        {
            ArgumentNullException.ThrowIfNull(title);
            ArgumentNullException.ThrowIfNull(segments);
            ArgumentNullException.ThrowIfNull(assetIds);
            List<ValidationIssue> issues = [];
            string path = IssuePath.Of(title);
            if (segments.Count == 0)
            {
                issues.Add(ValidationIssue.Warning("segment.none", path, "the title has no segments yet, so it has no content."));
                return issues;
            }

            foreach (IGrouping<int, TitleSegment> group in segments.GroupBy(segment => segment.SortOrder).Where(group => group.Count() > 1))
            {
                issues.Add(ValidationIssue.Error(
                    "segment.duplicate-order",
                    path,
                    string.Create(CultureInfo.InvariantCulture, $"{group.Count()} segments share order {group.Key}.")));
            }

            foreach (TitleSegment segment in segments.OrderBy(segment => segment.SortOrder))
            {
                string at = string.Create(CultureInfo.InvariantCulture, $"{path} segment {segment.SortOrder}");
                bool needsAsset = segment.SegmentKind is SegmentKind.SourceRange or SegmentKind.Still;
                if (needsAsset && segment.AssetId is null)
                {
                    issues.Add(ValidationIssue.Error("segment.no-asset", at, $"a {StudioEnumNames.ToName(segment.SegmentKind)} segment needs a source asset."));
                }
                else if (segment.AssetId is Guid assetId && !assetIds.Contains(assetId))
                {
                    issues.Add(ValidationIssue.Error("segment.unknown-asset", at, $"asset {assetId} is not part of this project."));
                }

                if (segment.SourceStart is { } start && segment.SourceEnd is { } end && end <= start)
                {
                    issues.Add(ValidationIssue.Error("segment.empty-range", at, $"the range ends ({end}) at or before it starts ({start})."));
                }

                if (segment.SegmentKind != SegmentKind.SourceRange && segment.Duration is null)
                {
                    issues.Add(ValidationIssue.Error("segment.no-duration", at, $"a {StudioEnumNames.ToName(segment.SegmentKind)} segment needs a duration."));
                }
            }

            return issues;
        }
    }
}
