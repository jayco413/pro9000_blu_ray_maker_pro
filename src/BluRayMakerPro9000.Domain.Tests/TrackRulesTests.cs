using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Tests
{
    public class TrackRulesTests
    {
        [Fact]
        public void DistinctTracksAreValid()
        {
            Assert.Empty(TrackRules.CheckAudio(SampleProject.Feature(), [Audio(1, "eng", "Stereo", true), Audio(2, "eng", "Commentary", false)]));
        }

        [Fact]
        public void StreamOrderMustBeUnique()
        {
            IReadOnlyList<ValidationIssue> issues = TrackRules.CheckAudio(SampleProject.Feature(), [Audio(1, "eng", "Stereo", false), Audio(1, "spa", "Stereo", false)]);

            Assert.Equal("audio.duplicate-order", Assert.Single(issues).Code);
        }

        [Fact]
        public void LanguageAndLabelMustBeUnique()
        {
            IReadOnlyList<ValidationIssue> issues = TrackRules.CheckAudio(SampleProject.Feature(), [Audio(1, "eng", "Stereo", false), Audio(2, "eng", "stereo ", false)]);

            Assert.Equal("audio.duplicate-language-label", Assert.Single(issues).Code);
        }

        [Fact]
        public void AtMostOneDefault()
        {
            IReadOnlyList<ValidationIssue> issues = TrackRules.CheckSubtitles(SampleProject.Feature(), [Subtitle(1, "eng", true), Subtitle(2, "spa", true)]);

            Assert.Equal("subtitle.several-defaults", Assert.Single(issues).Code);
        }

        [Fact]
        public void AtMost32SubtitleStreams()
        {
            List<SubtitleTrack> tracks = [.. Enumerable.Range(1, 33).Select(n => Subtitle(n, "eng", false) with { TrackLabel = $"Track {n}" })];

            Assert.Contains(TrackRules.CheckSubtitles(SampleProject.Feature(), tracks), issue => issue.Code == "subtitle.too-many");
        }

        private static AudioTrack Audio(int order, string language, string label, bool isDefault)
        {
            return new AudioTrack
            {
                AudioTrackId = Guid.NewGuid(),
                TitleId = SampleProject.TitleId,
                SortOrder = order,
                Language = LanguageCode.Parse(language),
                TrackLabel = label,
                IsDefault = isDefault,
            };
        }

        private static SubtitleTrack Subtitle(int order, string language, bool isDefault)
        {
            return new SubtitleTrack
            {
                SubtitleTrackId = Guid.NewGuid(),
                TitleId = SampleProject.TitleId,
                SortOrder = order,
                Language = LanguageCode.Parse(language),
                TrackLabel = language,
                AssetId = SampleProject.SubtitleAssetId,
                IsDefault = isDefault,
            };
        }
    }
}
