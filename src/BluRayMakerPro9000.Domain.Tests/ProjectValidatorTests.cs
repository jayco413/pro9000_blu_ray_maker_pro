using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Tests
{
    public class ProjectValidatorTests
    {
        [Fact]
        public void TheSampleProjectIsValidWithoutWarnings()
        {
            ValidationReport report = ProjectValidator.Validate(SampleProject.Valid());

            Assert.True(report.IsValid);
            Assert.Empty(report.Issues);
        }

        [Fact]
        public void TitleDurationComesFromTheSegments()
        {
            ProjectSnapshot snapshot = SampleProject.Valid() with
            {
                Segments = [SampleProject.Segment(0, 300_000, 1), SampleProject.Segment(1_000_000, 1_200_000, 2)],
                Chapters = [SampleProject.Chapter(1, 0), SampleProject.Chapter(2, 499_999), SampleProject.Chapter(3, 500_000)],
            };

            ValidationReport report = ProjectValidator.Validate(snapshot);

            ValidationIssue issue = Assert.Single(report.Errors);
            Assert.Equal("chapter.outside-duration", issue.Code);
            Assert.EndsWith("chapter 3", issue.Path, StringComparison.Ordinal);
        }

        [Fact]
        public void ExcludedRightsBlockAndUnclearedRightsWarn()
        {
            ProjectSnapshot excluded = SampleProject.Valid();
            excluded = excluded with { Assets = [.. excluded.Assets.Select(a => a with { RightsStatus = RightsStatus.Excluded })] };
            ProjectSnapshot unknown = SampleProject.Valid();
            unknown = unknown with { Assets = [.. unknown.Assets.Select(a => a with { RightsStatus = RightsStatus.Unknown })] };

            Assert.Contains(ProjectValidator.Validate(excluded).Errors, issue => issue.Code == "rights.excluded");
            ValidationReport unknownReport = ProjectValidator.Validate(unknown);
            Assert.True(unknownReport.IsValid);
            Assert.Contains(unknownReport.Warnings, issue => issue.Code == "rights.not-cleared");
        }

        [Fact]
        public void SegmentsNeedKnownAssets()
        {
            ProjectSnapshot snapshot = SampleProject.Valid() with
            {
                Segments = [SampleProject.Segment(0, 4_745_000) with { AssetId = Guid.NewGuid() }],
            };

            Assert.Contains(ProjectValidator.Validate(snapshot).Errors, issue => issue.Code == "segment.unknown-asset");
        }

        [Fact]
        public void TitleEndActionsMustReferenceExistingTitles()
        {
            ProjectSnapshot snapshot = SampleProject.Valid();
            snapshot = snapshot with
            {
                Titles = [snapshot.Titles[0] with { EndActionJson = $"{{\"kind\":\"play_next\",\"title\":\"{Guid.NewGuid()}\"}}" }],
            };

            Assert.Contains(ProjectValidator.Validate(snapshot).Errors, issue => issue.Code == "action.unknown-title");
        }

        [Fact]
        public void MenusAreCheckedForDeadEndsAndGeometry()
        {
            Guid menuId = Guid.NewGuid();
            Guid pageId = Guid.NewGuid();
            Guid buttonId = Guid.NewGuid();
            Guid textId = Guid.NewGuid();
            ProjectSnapshot snapshot = SampleProject.Valid() with
            {
                Menus = [new Menu { MenuId = menuId, ProjectId = SampleProject.ProjectId, MenuName = "main" }],
                MenuPages = [new MenuPage { MenuPageId = pageId, MenuId = menuId, PageNumber = 0, PageName = "Main", DefaultElementId = buttonId }],
                MenuElements =
                [
                    new MenuElement
                    {
                        MenuElementId = buttonId, MenuPageId = pageId, ElementKind = MenuElementKind.Button, ElementName = "play",
                        X = 1800, Y = 900, Width = 200, Height = 60, DownElementId = textId,
                        ActionJson = $"{{\"kind\":\"play_chapter\",\"title\":\"{SampleProject.TitleId}\",\"chapter\":9}}",
                    },
                    new MenuElement
                    {
                        MenuElementId = textId, MenuPageId = pageId, ElementKind = MenuElementKind.Text, ElementName = "caption",
                        X = 0, Y = 0, Width = 100, Height = 40,
                    },
                ],
            };

            IReadOnlyList<string> codes = [.. ProjectValidator.Validate(snapshot).Errors.Select(issue => issue.Code)];

            Assert.Contains("menu.element-outside-plane", codes);
            Assert.Contains("action.unknown-chapter", codes);
            Assert.Contains("menu.neighbor-not-button", codes);
        }

        [Fact]
        public void TitleTimelineIsUnknownWhenASegmentHasNoEnd()
        {
            TitleSegment open = SampleProject.Segment(0, 1000) with { SourceEnd = null };

            Assert.Null(TitleTimeline.GetDuration([open]));
            Assert.Equal(Timecode.FromMilliseconds(1000), TitleTimeline.GetDuration([SampleProject.Segment(0, 1000)]));
            Assert.Null(TitleTimeline.GetDuration([]));
        }
    }
}
