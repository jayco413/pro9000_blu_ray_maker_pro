using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Domain.Tests
{
    /// <summary>Builds small, valid project snapshots for rule tests.</summary>
    internal static class SampleProject
    {
        public static readonly Guid ProjectId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        public static readonly Guid AssetId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        public static readonly Guid TitleId = Guid.Parse("00000000-0000-0000-0000-000000000003");
        public static readonly Guid SubtitleAssetId = Guid.Parse("00000000-0000-0000-0000-000000000004");

        public static Title Feature()
        {
            return new Title { TitleId = TitleId, ProjectId = ProjectId, TitleKind = TitleKind.Feature, DisplayName = "Harbor Lights", SortOrder = 1 };
        }

        public static TitleSegment Segment(long startMs, long endMs, int order = 1)
        {
            return new TitleSegment
            {
                TitleSegmentId = Guid.NewGuid(),
                TitleId = TitleId,
                SortOrder = order,
                AssetId = AssetId,
                SourceStart = Timecode.FromMilliseconds(startMs),
                SourceEnd = Timecode.FromMilliseconds(endMs),
            };
        }

        public static Chapter Chapter(int number, long startMs)
        {
            return new Chapter
            {
                ChapterId = Guid.NewGuid(),
                TitleId = TitleId,
                ChapterNumber = number,
                ChapterName = $"Chapter {number}",
                Start = Timecode.FromMilliseconds(startMs),
            };
        }

        public static ProjectSnapshot Valid()
        {
            return new ProjectSnapshot
            {
                Project = new Project { ProjectId = ProjectId, Slug = "sample-disc", DisplayName = "Sample Disc", DiscTitle = "Sample Disc" },
                Assets =
                [
                    new Asset { AssetId = AssetId, ProjectId = ProjectId, AssetKind = AssetKind.Video, DisplayName = "final harbor lights.dv", SourcePath = "S:/x.dv", RightsStatus = RightsStatus.Owned },
                    new Asset { AssetId = SubtitleAssetId, ProjectId = ProjectId, AssetKind = AssetKind.Subtitle, DisplayName = "Harbor Lights - English.srt", SourcePath = "S:/x.srt", RightsStatus = RightsStatus.Owned },
                ],
                Titles = [Feature()],
                Segments = [Segment(0, 4_745_000)],
                Chapters = [Chapter(1, 0), Chapter(2, 600_000)],
                AudioTracks =
                [
                    new AudioTrack { AudioTrackId = Guid.NewGuid(), TitleId = TitleId, SortOrder = 1, Language = LanguageCode.Parse("eng"), TrackLabel = "Stereo", IsDefault = true },
                ],
                SubtitleTracks =
                [
                    new SubtitleTrack { SubtitleTrackId = Guid.NewGuid(), TitleId = TitleId, SortOrder = 1, Language = LanguageCode.Parse("eng"), TrackLabel = "English", AssetId = SubtitleAssetId },
                ],
            };
        }
    }
}
