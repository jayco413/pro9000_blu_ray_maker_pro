using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Validation
{
    /// <summary>
    /// Validates a whole project without touching a database or a file: project settings, assets, titles (segments,
    /// chapters, tracks, end actions) and menus.
    /// </summary>
    public static class ProjectValidator
    {
        /// <summary>Validates a project snapshot.</summary>
        public static ValidationReport Validate(ProjectSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            List<ValidationIssue> issues = [];
            CheckProject(snapshot, issues);
            CheckAssets(snapshot, issues);
            HashSet<Guid> assetIds = [.. snapshot.Assets.Select(asset => asset.AssetId)];
            foreach (Title title in snapshot.Titles.OrderBy(title => title.SortOrder).ThenBy(title => title.TitleId))
            {
                List<TitleSegment> segments = [.. snapshot.Segments.Where(segment => segment.TitleId == title.TitleId)];
                issues.AddRange(SegmentRules.Check(title, segments, assetIds));
                Timecode? duration = TitleTimeline.GetDuration(segments.OrderBy(segment => segment.SortOrder));
                issues.AddRange(ChapterRules.Check(title, [.. snapshot.Chapters.Where(chapter => chapter.TitleId == title.TitleId)], duration));
                issues.AddRange(TrackRules.CheckAudio(title, [.. snapshot.AudioTracks.Where(track => track.TitleId == title.TitleId)]));
                issues.AddRange(TrackRules.CheckSubtitles(title, [.. snapshot.SubtitleTracks.Where(track => track.TitleId == title.TitleId)]));
                issues.AddRange(ActionRules.Check(title.EndActionJson, $"{IssuePath.Of(title)} end action", snapshot));
                CheckTitleRights(snapshot, title, segments, issues);
            }

            foreach (IGrouping<int, Title> group in snapshot.Titles.GroupBy(title => title.SortOrder).Where(group => group.Count() > 1))
            {
                issues.Add(ValidationIssue.Warning(
                    "title.duplicate-order",
                    "project",
                    $"titles {string.Join(", ", group.Select(title => $"'{title.DisplayName}'"))} share sort order {group.Key}."));
            }

            issues.AddRange(MenuRules.Check(snapshot));
            return new ValidationReport(issues);
        }

        private static void CheckProject(ProjectSnapshot snapshot, List<ValidationIssue> issues)
        {
            Project project = snapshot.Project;
            if (!ProjectSlug.IsValid(project.Slug))
            {
                issues.Add(ValidationIssue.Error("project.slug", "project", $"'{project.Slug}' is not a valid slug."));
            }

            if (project.DiscCapacityBytes <= 0 || project.SafetyMarginBytes < 0 || project.SafetyMarginBytes >= project.DiscCapacityBytes)
            {
                issues.Add(ValidationIssue.Error("project.capacity", "project", "the capacity must be positive and the safety margin smaller than it."));
            }

            foreach ((string name, Guid? menuId) in new[] { ("first-play", project.FirstPlayMenuId), ("top", project.TopMenuId) })
            {
                if (menuId is Guid id && snapshot.Menus.All(menu => menu.MenuId != id))
                {
                    issues.Add(ValidationIssue.Error("project.unknown-menu", "project", $"the {name} menu is not one of the project's menus."));
                }
            }

            if (snapshot.Titles.Count == 0)
            {
                issues.Add(ValidationIssue.Warning("project.no-titles", "project", "the project has no titles yet."));
            }
        }

        private static void CheckAssets(ProjectSnapshot snapshot, List<ValidationIssue> issues)
        {
            foreach (Asset asset in snapshot.Assets.OrderBy(asset => asset.DisplayName, StringComparer.Ordinal))
            {
                string path = $"asset '{asset.DisplayName}'";
                if (string.IsNullOrWhiteSpace(asset.SourcePath) && asset.Content is null)
                {
                    issues.Add(ValidationIssue.Error("asset.no-location", path, "the asset has neither a source path nor inline content."));
                }

                if (asset.Content is { Length: > DomainLimits.MaximumInlineContentBytes })
                {
                    issues.Add(ValidationIssue.Error("asset.content-too-large", path, "inline content is limited to 16 MiB; reference the file by path instead."));
                }
            }
        }

        private static void CheckTitleRights(ProjectSnapshot snapshot, Title title, List<TitleSegment> segments, List<ValidationIssue> issues)
        {
            IEnumerable<Guid> used = segments.Select(segment => segment.AssetId)
                .Concat(snapshot.AudioTracks.Where(track => track.TitleId == title.TitleId).Select(track => track.AssetId))
                .Concat(snapshot.SubtitleTracks.Where(track => track.TitleId == title.TitleId).Select(track => (Guid?)track.AssetId))
                .OfType<Guid>()
                .Distinct();
            foreach (Asset asset in snapshot.Assets.Where(asset => used.Contains(asset.AssetId)).OrderBy(asset => asset.DisplayName, StringComparer.Ordinal))
            {
                if (asset.RightsStatus == RightsStatus.Excluded)
                {
                    issues.Add(ValidationIssue.Error("rights.excluded", IssuePath.Of(title), $"uses asset '{asset.DisplayName}', whose rights status is excluded."));
                }
                else if (asset.RightsStatus is RightsStatus.NeedsClearance or RightsStatus.Unknown)
                {
                    issues.Add(ValidationIssue.Warning(
                        "rights.not-cleared",
                        IssuePath.Of(title),
                        $"uses asset '{asset.DisplayName}', whose rights status is {StudioEnumNames.ToName(asset.RightsStatus)}."));
                }
            }
        }
    }
}
