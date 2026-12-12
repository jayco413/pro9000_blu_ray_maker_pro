using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Tests
{
    public class ChapterRulesTests
    {
        private static readonly Timecode Duration = Timecode.FromMilliseconds(4_745_000);

        [Fact]
        public void OrderedChaptersInsideTheTitleAreValid()
        {
            IReadOnlyList<ValidationIssue> issues = ChapterRules.Check(
                SampleProject.Feature(), [SampleProject.Chapter(1, 0), SampleProject.Chapter(2, 60_000)], Duration);

            Assert.Empty(issues);
        }

        [Fact]
        public void AChapterAtOrAfterTheEndIsAnError()
        {
            IReadOnlyList<ValidationIssue> issues = ChapterRules.Check(
                SampleProject.Feature(), [SampleProject.Chapter(1, 0), SampleProject.Chapter(2, 4_745_000)], Duration);

            ValidationIssue issue = Assert.Single(issues);
            Assert.Equal("chapter.outside-duration", issue.Code);
            Assert.Equal(ValidationSeverity.Error, issue.Severity);
            Assert.Contains("chapter 2", issue.Path, StringComparison.Ordinal);
        }

        [Fact]
        public void ThumbnailsMustAlsoBeInsideTheTitle()
        {
            Chapter chapter = SampleProject.Chapter(1, 0) with { Thumbnail = Timecode.FromMilliseconds(5_000_000) };

            IReadOnlyList<ValidationIssue> issues = ChapterRules.Check(SampleProject.Feature(), [chapter], Duration);

            Assert.Contains(issues, issue => issue.Code == "chapter.thumbnail-outside-duration");
        }

        [Fact]
        public void StartTimesMustIncreaseWithTheChapterNumber()
        {
            IReadOnlyList<ValidationIssue> issues = ChapterRules.Check(
                SampleProject.Feature(), [SampleProject.Chapter(1, 0), SampleProject.Chapter(2, 90_000), SampleProject.Chapter(3, 90_000)], Duration);

            Assert.Contains(issues, issue => issue.Code == "chapter.not-increasing" && issue.Path.EndsWith("chapter 3", StringComparison.Ordinal));
        }

        [Fact]
        public void NumbersMustRunFromOneWithoutGapsOrDuplicates()
        {
            IReadOnlyList<ValidationIssue> gap = ChapterRules.Check(
                SampleProject.Feature(), [SampleProject.Chapter(1, 0), SampleProject.Chapter(3, 10_000)], Duration);
            IReadOnlyList<ValidationIssue> duplicate = ChapterRules.Check(
                SampleProject.Feature(), [SampleProject.Chapter(1, 0), SampleProject.Chapter(1, 10_000)], Duration);

            Assert.Contains(gap, issue => issue.Code == "chapter.number-gap");
            Assert.Contains(duplicate, issue => issue.Code == "chapter.duplicate-number");
        }

        [Fact]
        public void UnknownDurationIsReportedAsASkippedCheckNotAPass()
        {
            IReadOnlyList<ValidationIssue> issues = ChapterRules.Check(
                SampleProject.Feature(), [SampleProject.Chapter(1, 0), SampleProject.Chapter(2, 999_999_999)], duration: null);

            ValidationIssue issue = Assert.Single(issues);
            Assert.Equal("chapter.duration-unknown", issue.Code);
            Assert.Equal(ValidationSeverity.Warning, issue.Severity);
        }

        [Fact]
        public void AFirstChapterAfterZeroIsAWarning()
        {
            IReadOnlyList<ValidationIssue> issues = ChapterRules.Check(SampleProject.Feature(), [SampleProject.Chapter(1, 5_000)], Duration);

            Assert.Equal("chapter.first-not-at-zero", Assert.Single(issues).Code);
        }

        [Fact]
        public void AFeatureWithoutChaptersIsAWarning()
        {
            Assert.Equal("chapter.none", Assert.Single(ChapterRules.Check(SampleProject.Feature(), [], Duration)).Code);
        }

        [Fact]
        public void MoreThan999ChaptersIsAnError()
        {
            List<Chapter> chapters = [.. Enumerable.Range(1, 1000).Select(n => SampleProject.Chapter(n, (n - 1) * 1000L))];

            IReadOnlyList<ValidationIssue> issues = ChapterRules.Check(SampleProject.Feature(), chapters, Timecode.FromMilliseconds(2_000_000));

            Assert.Contains(issues, issue => issue.Code == "chapter.too-many");
        }
    }
}
