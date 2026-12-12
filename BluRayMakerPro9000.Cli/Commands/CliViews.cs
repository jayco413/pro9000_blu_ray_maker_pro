using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;

namespace BluRayMakerPro9000.Cli.Commands
{
    /// <summary>
    /// The JSON shapes the verbs print (stable, camelCase, database enum names, timecodes as <c>hh:mm:ss.fff</c>).
    /// </summary>
    public static class CliViews
    {
        /// <summary>Shapes a project.</summary>
        public static object Project(Project project)
        {
            ArgumentNullException.ThrowIfNull(project);
            return new
            {
                projectId = project.ProjectId,
                slug = project.Slug,
                displayName = project.DisplayName,
                discTitle = project.DiscTitle,
                videoSystem = StudioEnumNames.ToName(project.VideoSystem),
                discCapacityBytes = project.DiscCapacityBytes,
                isArchived = project.IsArchived,
                rowVersion = project.RowVersion,
                modifiedBy = project.Audit?.ModifiedBy,
                modifiedDate = project.Audit?.ModifiedDate,
            };
        }

        /// <summary>Shapes an asset.</summary>
        public static object Asset(Asset asset)
        {
            ArgumentNullException.ThrowIfNull(asset);
            return new
            {
                assetId = asset.AssetId,
                assetKind = StudioEnumNames.ToName(asset.AssetKind),
                displayName = asset.DisplayName,
                sourcePath = asset.SourcePath,
                isReadOnlySource = asset.IsReadOnlySource,
                sizeBytes = asset.SizeBytes,
                lastWriteDateTime = asset.LastWriteDateTime,
                rightsStatus = StudioEnumNames.ToName(asset.RightsStatus),
                rowVersion = asset.RowVersion,
            };
        }

        /// <summary>Shapes a title summary.</summary>
        public static object Title(TitleSummary summary)
        {
            ArgumentNullException.ThrowIfNull(summary);
            Title title = summary.Title;
            return new
            {
                titleId = title.TitleId,
                sortOrder = title.SortOrder,
                titleKind = StudioEnumNames.ToName(title.TitleKind),
                displayName = title.DisplayName,
                productionNumber = title.ProductionNumber,
                releaseYear = title.ReleaseYear,
                duration = summary.Duration?.ToString(),
                segmentCount = summary.SegmentCount,
                chapterCount = summary.ChapterCount,
                rowVersion = title.RowVersion,
            };
        }

        /// <summary>Shapes a chapter.</summary>
        public static object Chapter(Chapter chapter)
        {
            ArgumentNullException.ThrowIfNull(chapter);
            return new
            {
                chapterId = chapter.ChapterId,
                chapterNumber = chapter.ChapterNumber,
                chapterName = chapter.ChapterName,
                start = chapter.Start.ToString(),
                thumbnail = chapter.Thumbnail?.ToString(),
            };
        }

        /// <summary>Shapes a validation issue.</summary>
        public static object Issue(ValidationIssue issue)
        {
            ArgumentNullException.ThrowIfNull(issue);
            return new { severity = issue.Severity.ToString().ToLowerInvariant(), code = issue.Code, path = issue.Path, message = issue.Message };
        }

        /// <summary>Formats an issue as one line.</summary>
        public static string IssueLine(ValidationIssue issue)
        {
            ArgumentNullException.ThrowIfNull(issue);
            return $"  {issue.Severity.ToString().ToLowerInvariant(),-7} {issue.Code}  {issue.Path}: {issue.Message}";
        }
    }
}
