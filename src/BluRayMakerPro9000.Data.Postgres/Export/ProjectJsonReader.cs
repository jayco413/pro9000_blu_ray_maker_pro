using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// Reads export JSON written by <see cref="ProjectJsonWriter"/> back into a snapshot (for import into an empty
    /// project). Absent members read as null or their schema default.
    /// </summary>
    public static class ProjectJsonReader
    {
        /// <summary>Parses export JSON.</summary>
        /// <exception cref="ProjectExportFormatException">The text is not a version-1 studio project export.</exception>
        public static ProjectSnapshot Read(string json)
        {
            JsonObject root;
            try
            {
                root = JsonNode.Parse(json) as JsonObject ?? throw new ProjectExportFormatException("The export is not a JSON object.");
            }
            catch (JsonException exception)
            {
                throw new ProjectExportFormatException($"The export is not valid JSON: {exception.Message}", exception);
            }

            if (Str(root, "format") != ProjectExportFormat.FormatName)
            {
                throw new ProjectExportFormatException($"The file is not a Blu Ray Maker Pro 9000 project export (format is not '{ProjectExportFormat.FormatName}').");
            }

            if (Int(root, "schemaVersion") != ProjectExportFormat.SchemaVersion)
            {
                throw new ProjectExportFormatException(
                    $"The export has schema version {root["schemaVersion"]}; this build reads version {ProjectExportFormat.SchemaVersion}.");
            }

            try
            {
                return ReadSnapshot(root);
            }
            catch (Exception exception) when (exception is FormatException or InvalidOperationException or KeyNotFoundException)
            {
                throw new ProjectExportFormatException($"The export is incomplete or malformed: {exception.Message}", exception);
            }
        }

        private static ProjectSnapshot ReadSnapshot(JsonObject root)
        {
            JsonObject p = Obj(root, "project");
            Guid projectId = ReqGuid(p, "projectId");
            Project project = new()
            {
                ProjectId = projectId,
                Slug = ReqStr(p, "slug"),
                DisplayName = ReqStr(p, "displayName"),
                DiscTitle = ReqStr(p, "discTitle"),
                DiscCapacityBytes = Long(p, "discCapacityBytes") ?? DomainLimits.Bd25CapacityBytes,
                SafetyMarginBytes = Long(p, "safetyMarginBytes") ?? 0,
                VideoSystem = StudioEnumNames.Parse<VideoSystem>(Str(p, "videoSystem") ?? "ntsc"),
                IsRegionFree = Bool(p, "isRegionFree") ?? true,
                FirstPlayMenuId = OptGuid(p, "firstPlayMenuId"),
                TopMenuId = OptGuid(p, "topMenuId"),
                MediaWorkspacePath = Str(p, "mediaWorkspacePath"),
                IsArchived = Bool(p, "isArchived") ?? false,
                SettingsJson = Embedded(p, "settings") ?? "{}",
            };

            List<Title> titles = [];
            List<TitleSegment> segments = [];
            List<Chapter> chapters = [];
            List<AudioTrack> audio = [];
            List<SubtitleTrack> subtitles = [];
            foreach (JsonObject t in Items(root, "titles"))
            {
                Guid titleId = ReqGuid(t, "titleId");
                titles.Add(new Title
                {
                    TitleId = titleId,
                    ProjectId = projectId,
                    TitleKind = StudioEnumNames.Parse<TitleKind>(ReqStr(t, "titleKind")),
                    ProductionNumber = Str(t, "productionNumber"),
                    DisplayName = ReqStr(t, "displayName"),
                    ReleaseYear = Int(t, "releaseYear"),
                    SortOrder = Int(t, "sortOrder") ?? 0,
                    EncodeProfileId = OptGuid(t, "encodeProfileId"),
                    PriorityWeight = t["priorityWeight"]?.GetValue<decimal>() ?? 1.0m,
                    EndActionJson = Embedded(t, "endAction") ?? "{\"kind\":\"return_to_menu\"}",
                    IsInPlayAll = Bool(t, "isInPlayAll") ?? false,
                    Notes = Str(t, "notes"),
                });
                segments.AddRange(Items(t, "segments").Select(s => new TitleSegment
                {
                    TitleSegmentId = ReqGuid(s, "titleSegmentId"),
                    TitleId = titleId,
                    SortOrder = Int(s, "sortOrder") ?? 0,
                    SegmentKind = StudioEnumNames.Parse<SegmentKind>(Str(s, "segmentKind") ?? "source_range"),
                    AssetId = OptGuid(s, "assetId"),
                    SourceStart = Tc(s, "sourceStartMs"),
                    SourceEnd = Tc(s, "sourceEndMs"),
                    Duration = Tc(s, "durationMs"),
                    SettingsJson = Embedded(s, "settings") ?? "{}",
                }));
                chapters.AddRange(Items(t, "chapters").Select(c => new Chapter
                {
                    ChapterId = ReqGuid(c, "chapterId"),
                    TitleId = titleId,
                    ChapterNumber = Int(c, "chapterNumber") ?? throw new FormatException("a chapter has no chapterNumber"),
                    ChapterName = ReqStr(c, "chapterName"),
                    Start = Tc(c, "startMs") ?? throw new FormatException("a chapter has no startMs"),
                    Thumbnail = Tc(c, "thumbnailMs"),
                }));
                audio.AddRange(Items(t, "audioTracks").Select(a => new AudioTrack
                {
                    AudioTrackId = ReqGuid(a, "audioTrackId"),
                    TitleId = titleId,
                    SortOrder = Int(a, "sortOrder") ?? 0,
                    Language = LanguageCode.Parse(ReqStr(a, "languageCode")),
                    TrackLabel = ReqStr(a, "trackLabel"),
                    AssetId = OptGuid(a, "assetId"),
                    OffsetMilliseconds = Long(a, "offsetMs") ?? 0,
                    IsCommentary = Bool(a, "isCommentary") ?? false,
                    IsDefault = Bool(a, "isDefault") ?? false,
                    SettingsJson = Embedded(a, "settings") ?? "{}",
                }));
                subtitles.AddRange(Items(t, "subtitleTracks").Select(s => new SubtitleTrack
                {
                    SubtitleTrackId = ReqGuid(s, "subtitleTrackId"),
                    TitleId = titleId,
                    SortOrder = Int(s, "sortOrder") ?? 0,
                    Language = LanguageCode.Parse(ReqStr(s, "languageCode")),
                    TrackLabel = ReqStr(s, "trackLabel"),
                    AssetId = ReqGuid(s, "assetId"),
                    IsDefault = Bool(s, "isDefault") ?? false,
                    IsForced = Bool(s, "isForced") ?? false,
                    IsHearingImpaired = Bool(s, "isHearingImpaired") ?? false,
                    SettingsJson = Embedded(s, "settings") ?? "{}",
                }));
            }

            List<Menu> menus = [];
            List<MenuPage> pages = [];
            List<MenuElement> elements = [];
            foreach (JsonObject m in Items(root, "menus"))
            {
                Guid menuId = ReqGuid(m, "menuId");
                menus.Add(new Menu
                {
                    MenuId = menuId,
                    ProjectId = projectId,
                    MenuName = ReqStr(m, "menuName"),
                    MenuKind = StudioEnumNames.Parse<MenuKind>(Str(m, "menuKind") ?? "full_screen"),
                    BackgroundAssetId = OptGuid(m, "backgroundAssetId"),
                    MusicAssetId = OptGuid(m, "musicAssetId"),
                    LoopDuration = Tc(m, "loopDurationMs"),
                    SettingsJson = Embedded(m, "settings") ?? "{}",
                });
                foreach (JsonObject pg in Items(m, "pages"))
                {
                    Guid pageId = ReqGuid(pg, "menuPageId");
                    pages.Add(new MenuPage
                    {
                        MenuPageId = pageId,
                        MenuId = menuId,
                        PageNumber = Int(pg, "pageNumber") ?? 0,
                        PageName = ReqStr(pg, "pageName"),
                        BackgroundAssetId = OptGuid(pg, "backgroundAssetId"),
                        DefaultElementId = OptGuid(pg, "defaultElementId"),
                        SettingsJson = Embedded(pg, "settings") ?? "{}",
                    });
                    elements.AddRange(Items(pg, "elements").Select(e => ReadElement(e, pageId)));
                }
            }

            return new ProjectSnapshot
            {
                Project = project,
                Assets = [.. Items(root, "assets").Select(a => ReadAsset(a, projectId))],
                EncodeProfiles = [.. Items(root, "encodeProfiles").Select(e => new EncodeProfile
                {
                    EncodeProfileId = ReqGuid(e, "encodeProfileId"),
                    ProjectId = projectId,
                    ProfileName = ReqStr(e, "profileName"),
                    VideoSettingsJson = Embedded(e, "videoSettings") ?? "{}",
                    AudioSettingsJson = Embedded(e, "audioSettings") ?? "{}",
                })],
                Titles = titles,
                Segments = segments,
                Chapters = chapters,
                AudioTracks = audio,
                SubtitleTracks = subtitles,
                Menus = menus,
                MenuPages = pages,
                MenuElements = elements,
            };
        }

        private static Asset ReadAsset(JsonObject a, Guid projectId)
        {
            string? content = Str(a, "contentBase64");
            return new Asset
            {
                AssetId = ReqGuid(a, "assetId"),
                ProjectId = projectId,
                AssetKind = StudioEnumNames.Parse<AssetKind>(ReqStr(a, "assetKind")),
                DisplayName = ReqStr(a, "displayName"),
                SourcePath = Str(a, "sourcePath"),
                IsReadOnlySource = Bool(a, "isReadOnlySource") ?? true,
                SizeBytes = Long(a, "sizeBytes"),
                LastWriteDateTime = Time(a, "lastWriteDateTime"),
                QuickHash = Str(a, "quickHash"),
                FullSha256 = Str(a, "fullSha256"),
                ProbeJson = Embedded(a, "probe"),
                ProbeDateTime = Time(a, "probeDateTime"),
                Content = content is null ? null : Convert.FromBase64String(content),
                ContentType = Str(a, "contentType"),
                RightsStatus = StudioEnumNames.Parse<RightsStatus>(Str(a, "rightsStatus") ?? "unknown"),
                RightsNote = Str(a, "rightsNote"),
                Notes = Str(a, "notes"),
            };
        }

        private static MenuElement ReadElement(JsonObject e, Guid pageId)
        {
            return new MenuElement
            {
                MenuElementId = ReqGuid(e, "menuElementId"),
                MenuPageId = pageId,
                ElementKind = StudioEnumNames.Parse<MenuElementKind>(ReqStr(e, "elementKind")),
                ElementName = ReqStr(e, "elementName"),
                X = Int(e, "x") ?? 0,
                Y = Int(e, "y") ?? 0,
                Width = Int(e, "width") ?? 0,
                Height = Int(e, "height") ?? 0,
                ZOrder = Int(e, "zOrder") ?? 0,
                LabelText = Str(e, "labelText"),
                StyleJson = Embedded(e, "style") ?? "{}",
                NormalAssetId = OptGuid(e, "normalAssetId"),
                SelectedAssetId = OptGuid(e, "selectedAssetId"),
                ActivatedAssetId = OptGuid(e, "activatedAssetId"),
                UpElementId = OptGuid(e, "upElementId"),
                DownElementId = OptGuid(e, "downElementId"),
                LeftElementId = OptGuid(e, "leftElementId"),
                RightElementId = OptGuid(e, "rightElementId"),
                ActionJson = Embedded(e, "action"),
                IsAutoAction = Bool(e, "isAutoAction") ?? false,
            };
        }

        private static JsonObject Obj(JsonObject parent, string name) =>
            parent[name] as JsonObject ?? throw new FormatException($"'{name}' is missing or not an object");

        private static IEnumerable<JsonObject> Items(JsonObject parent, string name) =>
            (parent[name] as JsonArray)?.OfType<JsonObject>() ?? [];

        private static string? Str(JsonObject o, string name) => o[name]?.GetValue<string>();

        private static string ReqStr(JsonObject o, string name) => Str(o, name) ?? throw new FormatException($"'{name}' is required");

        private static int? Int(JsonObject o, string name) => o[name]?.GetValue<int>();

        private static long? Long(JsonObject o, string name) => o[name]?.GetValue<long>();

        private static bool? Bool(JsonObject o, string name) => o[name]?.GetValue<bool>();

        private static Guid ReqGuid(JsonObject o, string name) => Guid.Parse(ReqStr(o, name), CultureInfo.InvariantCulture);

        private static Guid? OptGuid(JsonObject o, string name) => Str(o, name) is string text ? Guid.Parse(text, CultureInfo.InvariantCulture) : null;

        private static Timecode? Tc(JsonObject o, string name) => Long(o, name) is long ms ? Timecode.FromMilliseconds(ms) : null;

        private static DateTimeOffset? Time(JsonObject o, string name) =>
            Str(o, name) is string text ? DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal) : null;

        private static string? Embedded(JsonObject o, string name) => o[name]?.ToJsonString();
    }
}
