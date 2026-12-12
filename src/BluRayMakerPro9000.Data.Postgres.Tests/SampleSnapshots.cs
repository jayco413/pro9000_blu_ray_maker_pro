using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Data.Postgres.Tests
{
    /// <summary>A small but complete project snapshot exercising every exported table.</summary>
    internal static class SampleSnapshots
    {
        public static ProjectSnapshot Complete(string slug)
        {
            Guid projectId = Guid.NewGuid();
            Guid video = Guid.NewGuid();
            Guid srt = Guid.NewGuid();
            Guid png = Guid.NewGuid();
            Guid profile = Guid.NewGuid();
            Guid feature = Guid.NewGuid();
            Guid trailer = Guid.NewGuid();
            Guid menu = Guid.NewGuid();
            Guid page = Guid.NewGuid();
            Guid play = Guid.NewGuid();
            Guid scenes = Guid.NewGuid();
            return new ProjectSnapshot
            {
                Project = new Project
                {
                    ProjectId = projectId,
                    Slug = slug,
                    DisplayName = "Sample: Cross-Town \u00e9dition",
                    DiscTitle = "SAMPLE",
                    SafetyMarginBytes = 500_000_000,
                    SettingsJson = "{\"zeta\":1,\"alpha\":{\"b\":2,\"a\":1}}",
                    FirstPlayMenuId = menu,
                    TopMenuId = menu,
                },
                Assets =
                [
                    new Asset
                    {
                        AssetId = video, ProjectId = projectId, AssetKind = AssetKind.Video, DisplayName = "feature.dv", SourcePath = "S:/films/feature.dv",
                        SizeBytes = 17_000_000_000, LastWriteDateTime = new DateTimeOffset(2008, 5, 1, 12, 30, 15, TimeSpan.Zero),
                        RightsStatus = RightsStatus.Owned, ProbeJson = "{\"format\":{\"duration\":\"4745.0\"}}",
                    },
                    new Asset { AssetId = srt, ProjectId = projectId, AssetKind = AssetKind.Subtitle, DisplayName = "feature - English.srt", SourcePath = "S:/films/feature - English.srt", RightsStatus = RightsStatus.Owned },
                    new Asset { AssetId = png, ProjectId = projectId, AssetKind = AssetKind.Image, DisplayName = "button.png", Content = [0x89, 0x50, 0x4E, 0x47, 0, 1, 2], ContentType = "image/png", IsReadOnlySource = false, RightsStatus = RightsStatus.Owned },
                ],
                EncodeProfiles = [new EncodeProfile { EncodeProfileId = profile, ProjectId = projectId, ProfileName = "feature-sd", VideoSettingsJson = "{\"crf\":16}" }],
                Titles =
                [
                    new Title
                    {
                        TitleId = feature, ProjectId = projectId, TitleKind = TitleKind.Feature, ProductionNumber = "01", DisplayName = "Feature", ReleaseYear = 2007,
                        SortOrder = 1, EncodeProfileId = profile, PriorityWeight = 2.5m, IsInPlayAll = true,
                        EndActionJson = $"{{\"kind\":\"play_next\",\"title\":\"{trailer}\"}}",
                    },
                    new Title { TitleId = trailer, ProjectId = projectId, TitleKind = TitleKind.Trailer, DisplayName = "Trailer", SortOrder = 2 },
                ],
                Segments =
                [
                    new TitleSegment { TitleSegmentId = Guid.NewGuid(), TitleId = feature, SortOrder = 1, AssetId = video, SourceStart = Timecode.Zero, SourceEnd = Timecode.FromMilliseconds(4_745_000) },
                    new TitleSegment { TitleSegmentId = Guid.NewGuid(), TitleId = trailer, SortOrder = 1, SegmentKind = SegmentKind.Black, Duration = Timecode.FromMilliseconds(2000) },
                ],
                Chapters =
                [
                    new Chapter { ChapterId = Guid.NewGuid(), TitleId = feature, ChapterNumber = 1, ChapterName = "Opening", Start = Timecode.Zero },
                    new Chapter { ChapterId = Guid.NewGuid(), TitleId = feature, ChapterNumber = 2, ChapterName = "The Lake", Start = Timecode.FromMilliseconds(612_345), Thumbnail = Timecode.FromMilliseconds(615_000) },
                ],
                AudioTracks =
                [
                    new AudioTrack { AudioTrackId = Guid.NewGuid(), TitleId = feature, SortOrder = 1, Language = LanguageCode.Parse("eng"), TrackLabel = "Stereo", IsDefault = true },
                    new AudioTrack { AudioTrackId = Guid.NewGuid(), TitleId = feature, SortOrder = 2, Language = LanguageCode.Parse("eng"), TrackLabel = "Commentary", IsCommentary = true, OffsetMilliseconds = -40 },
                ],
                SubtitleTracks = [new SubtitleTrack { SubtitleTrackId = Guid.NewGuid(), TitleId = feature, SortOrder = 1, Language = LanguageCode.Parse("eng"), TrackLabel = "English", AssetId = srt }],
                Menus = [new Menu { MenuId = menu, ProjectId = projectId, MenuName = "main", LoopDuration = Timecode.FromMilliseconds(30_000) }],
                MenuPages = [new MenuPage { MenuPageId = page, MenuId = menu, PageNumber = 0, PageName = "Main", DefaultElementId = play }],
                MenuElements =
                [
                    new MenuElement
                    {
                        MenuElementId = play, MenuPageId = page, ElementKind = MenuElementKind.Button, ElementName = "play", X = 100, Y = 800, Width = 300, Height = 60,
                        LabelText = "Play", NormalAssetId = png, DownElementId = scenes, ActionJson = $"{{\"kind\":\"play_title\",\"title\":\"{feature}\"}}",
                    },
                    new MenuElement
                    {
                        MenuElementId = scenes, MenuPageId = page, ElementKind = MenuElementKind.Button, ElementName = "scenes", X = 100, Y = 880, Width = 300, Height = 60,
                        UpElementId = play, ActionJson = $"{{\"kind\":\"play_chapter\",\"title\":\"{feature}\",\"chapter\":2}}",
                    },
                ],
            };
        }
    }
}
