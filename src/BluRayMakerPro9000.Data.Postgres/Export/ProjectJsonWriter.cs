using System.Globalization;
using System.Text.Json.Nodes;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// Writes a project snapshot as the deterministic export JSON: <c>"sourceOfTruth": "database"</c>, sorted members,
    /// children nested under their parents in a stable order, ids kept, audit columns and row versions left out (they
    /// describe the database copy, not the project; the provenance sidecar records them).
    /// </summary>
    public static class ProjectJsonWriter
    {
        /// <summary>Serialises a snapshot.</summary>
        public static string Write(ProjectSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            Project project = snapshot.Project;
            JsonObject root = new()
            {
                ["format"] = ProjectExportFormat.FormatName,
                ["schemaVersion"] = ProjectExportFormat.SchemaVersion,
                ["sourceOfTruth"] = ProjectExportFormat.SourceOfTruth,
                ["project"] = Compact(new JsonObject
                {
                    ["projectId"] = Id(project.ProjectId),
                    ["slug"] = project.Slug,
                    ["displayName"] = project.DisplayName,
                    ["discTitle"] = project.DiscTitle,
                    ["discCapacityBytes"] = project.DiscCapacityBytes,
                    ["safetyMarginBytes"] = project.SafetyMarginBytes,
                    ["videoSystem"] = StudioEnumNames.ToName(project.VideoSystem),
                    ["isRegionFree"] = project.IsRegionFree,
                    ["firstPlayMenuId"] = Id(project.FirstPlayMenuId),
                    ["topMenuId"] = Id(project.TopMenuId),
                    ["mediaWorkspacePath"] = project.MediaWorkspacePath,
                    ["isArchived"] = project.IsArchived,
                    ["settings"] = CanonicalJson.ParseEmbedded(project.SettingsJson),
                }),
                ["assets"] = Array(snapshot.Assets
                    .OrderBy(a => a.DisplayName, StringComparer.Ordinal).ThenBy(a => a.SourcePath, StringComparer.Ordinal).ThenBy(a => a.AssetId)
                    .Select(WriteAsset)),
                ["encodeProfiles"] = Array(snapshot.EncodeProfiles
                    .OrderBy(p => p.ProfileName, StringComparer.Ordinal).ThenBy(p => p.EncodeProfileId)
                    .Select(p => Compact(new JsonObject
                    {
                        ["encodeProfileId"] = Id(p.EncodeProfileId),
                        ["profileName"] = p.ProfileName,
                        ["videoSettings"] = CanonicalJson.ParseEmbedded(p.VideoSettingsJson),
                        ["audioSettings"] = CanonicalJson.ParseEmbedded(p.AudioSettingsJson),
                    }))),
                ["titles"] = Array(snapshot.Titles.OrderBy(t => t.SortOrder).ThenBy(t => t.TitleId).Select(t => WriteTitle(snapshot, t))),
                ["menus"] = Array(snapshot.Menus.OrderBy(m => m.MenuName, StringComparer.Ordinal).ThenBy(m => m.MenuId).Select(m => WriteMenu(snapshot, m))),
            };
            return CanonicalJson.Write(root);
        }

        private static JsonObject WriteAsset(Asset a)
        {
            return Compact(new JsonObject
            {
                ["assetId"] = Id(a.AssetId),
                ["assetKind"] = StudioEnumNames.ToName(a.AssetKind),
                ["displayName"] = a.DisplayName,
                ["sourcePath"] = a.SourcePath,
                ["isReadOnlySource"] = a.IsReadOnlySource,
                ["sizeBytes"] = a.SizeBytes,
                ["lastWriteDateTime"] = Time(a.LastWriteDateTime),
                ["quickHash"] = a.QuickHash,
                ["fullSha256"] = a.FullSha256,
                ["probe"] = CanonicalJson.ParseEmbedded(a.ProbeJson),
                ["probeDateTime"] = Time(a.ProbeDateTime),

                // Inline design assets are small images, fonts and sounds; base64 is the embedded-binary exception.
                ["contentBase64"] = a.Content is null ? null : Convert.ToBase64String(a.Content),
                ["contentType"] = a.ContentType,
                ["rightsStatus"] = StudioEnumNames.ToName(a.RightsStatus),
                ["rightsNote"] = a.RightsNote,
                ["notes"] = a.Notes,
            });
        }

        private static JsonObject WriteTitle(ProjectSnapshot snapshot, Title t)
        {
            return Compact(new JsonObject
            {
                ["titleId"] = Id(t.TitleId),
                ["titleKind"] = StudioEnumNames.ToName(t.TitleKind),
                ["productionNumber"] = t.ProductionNumber,
                ["displayName"] = t.DisplayName,
                ["releaseYear"] = t.ReleaseYear,
                ["sortOrder"] = t.SortOrder,
                ["encodeProfileId"] = Id(t.EncodeProfileId),
                ["priorityWeight"] = Normalize(t.PriorityWeight),
                ["endAction"] = CanonicalJson.ParseEmbedded(t.EndActionJson),
                ["isInPlayAll"] = t.IsInPlayAll,
                ["notes"] = t.Notes,
                ["segments"] = Array(snapshot.Segments.Where(s => s.TitleId == t.TitleId).OrderBy(s => s.SortOrder).ThenBy(s => s.TitleSegmentId)
                    .Select(s => Compact(new JsonObject
                    {
                        ["titleSegmentId"] = Id(s.TitleSegmentId),
                        ["sortOrder"] = s.SortOrder,
                        ["segmentKind"] = StudioEnumNames.ToName(s.SegmentKind),
                        ["assetId"] = Id(s.AssetId),
                        ["sourceStartMs"] = Ms(s.SourceStart),
                        ["sourceEndMs"] = Ms(s.SourceEnd),
                        ["durationMs"] = Ms(s.Duration),
                        ["settings"] = CanonicalJson.ParseEmbedded(s.SettingsJson),
                    }))),
                ["chapters"] = Array(snapshot.Chapters.Where(c => c.TitleId == t.TitleId).OrderBy(c => c.ChapterNumber).ThenBy(c => c.ChapterId)
                    .Select(c => Compact(new JsonObject
                    {
                        ["chapterId"] = Id(c.ChapterId),
                        ["chapterNumber"] = c.ChapterNumber,
                        ["chapterName"] = c.ChapterName,
                        ["startMs"] = c.Start.TotalMilliseconds,
                        ["start"] = c.Start.ToString(),
                        ["thumbnailMs"] = Ms(c.Thumbnail),
                    }))),
                ["audioTracks"] = Array(snapshot.AudioTracks.Where(a => a.TitleId == t.TitleId).OrderBy(a => a.SortOrder).ThenBy(a => a.AudioTrackId)
                    .Select(a => Compact(new JsonObject
                    {
                        ["audioTrackId"] = Id(a.AudioTrackId),
                        ["sortOrder"] = a.SortOrder,
                        ["languageCode"] = a.Language.Value,
                        ["trackLabel"] = a.TrackLabel,
                        ["assetId"] = Id(a.AssetId),
                        ["offsetMs"] = a.OffsetMilliseconds,
                        ["isCommentary"] = a.IsCommentary,
                        ["isDefault"] = a.IsDefault,
                        ["settings"] = CanonicalJson.ParseEmbedded(a.SettingsJson),
                    }))),
                ["subtitleTracks"] = Array(snapshot.SubtitleTracks.Where(s => s.TitleId == t.TitleId).OrderBy(s => s.SortOrder).ThenBy(s => s.SubtitleTrackId)
                    .Select(s => Compact(new JsonObject
                    {
                        ["subtitleTrackId"] = Id(s.SubtitleTrackId),
                        ["sortOrder"] = s.SortOrder,
                        ["languageCode"] = s.Language.Value,
                        ["trackLabel"] = s.TrackLabel,
                        ["assetId"] = Id(s.AssetId),
                        ["isDefault"] = s.IsDefault,
                        ["isForced"] = s.IsForced,
                        ["isHearingImpaired"] = s.IsHearingImpaired,
                        ["settings"] = CanonicalJson.ParseEmbedded(s.SettingsJson),
                    }))),
            });
        }

        private static JsonObject WriteMenu(ProjectSnapshot snapshot, Menu m)
        {
            return Compact(new JsonObject
            {
                ["menuId"] = Id(m.MenuId),
                ["menuName"] = m.MenuName,
                ["menuKind"] = StudioEnumNames.ToName(m.MenuKind),
                ["backgroundAssetId"] = Id(m.BackgroundAssetId),
                ["musicAssetId"] = Id(m.MusicAssetId),
                ["loopDurationMs"] = Ms(m.LoopDuration),
                ["settings"] = CanonicalJson.ParseEmbedded(m.SettingsJson),
                ["pages"] = Array(snapshot.MenuPages.Where(p => p.MenuId == m.MenuId).OrderBy(p => p.PageNumber).ThenBy(p => p.MenuPageId)
                    .Select(p => Compact(new JsonObject
                    {
                        ["menuPageId"] = Id(p.MenuPageId),
                        ["pageNumber"] = p.PageNumber,
                        ["pageName"] = p.PageName,
                        ["backgroundAssetId"] = Id(p.BackgroundAssetId),
                        ["defaultElementId"] = Id(p.DefaultElementId),
                        ["settings"] = CanonicalJson.ParseEmbedded(p.SettingsJson),
                        ["elements"] = Array(snapshot.MenuElements.Where(e => e.MenuPageId == p.MenuPageId)
                            .OrderBy(e => e.ElementName, StringComparer.Ordinal).ThenBy(e => e.MenuElementId)
                            .Select(WriteElement)),
                    }))),
            });
        }

        private static JsonObject WriteElement(MenuElement e)
        {
            return Compact(new JsonObject
            {
                ["menuElementId"] = Id(e.MenuElementId),
                ["elementKind"] = StudioEnumNames.ToName(e.ElementKind),
                ["elementName"] = e.ElementName,
                ["x"] = e.X,
                ["y"] = e.Y,
                ["width"] = e.Width,
                ["height"] = e.Height,
                ["zOrder"] = e.ZOrder,
                ["labelText"] = e.LabelText,
                ["style"] = CanonicalJson.ParseEmbedded(e.StyleJson),
                ["normalAssetId"] = Id(e.NormalAssetId),
                ["selectedAssetId"] = Id(e.SelectedAssetId),
                ["activatedAssetId"] = Id(e.ActivatedAssetId),
                ["upElementId"] = Id(e.UpElementId),
                ["downElementId"] = Id(e.DownElementId),
                ["leftElementId"] = Id(e.LeftElementId),
                ["rightElementId"] = Id(e.RightElementId),
                ["action"] = CanonicalJson.ParseEmbedded(e.ActionJson),
                ["isAutoAction"] = e.IsAutoAction,
            });
        }

        /// <summary>Removes members whose value is null, so absent and null read the same and exports stay small.</summary>
        private static JsonObject Compact(JsonObject obj)
        {
            foreach (string key in obj.Where(member => member.Value is null).Select(member => member.Key).ToList())
            {
                obj.Remove(key);
            }

            return obj;
        }

        private static JsonArray Array(IEnumerable<JsonNode> items)
        {
            return [.. items];
        }

        /// <summary>
        /// Drops trailing zeros (numeric(6,3) returns 2.500 for 2.5), so the export does not depend on column scale.
        /// </summary>
        private static decimal Normalize(decimal value) => value / 1.000000000000000000000000000000000m;

        private static string? Id(Guid? id) => id?.ToString("D", CultureInfo.InvariantCulture);

        private static long? Ms(Timecode? value) => value?.TotalMilliseconds;

        private static string? Time(DateTimeOffset? value) => value?.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture);
    }
}
