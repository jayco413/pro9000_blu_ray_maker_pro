using System.Text.Json.Nodes;

namespace BluRayMakerPro9000.Domain.Models
{
    /// <summary>
    /// Gives every row of a snapshot a new id and rewrites every reference to it, including the title and menu ids
    /// inside navigation-action JSON, so a copy can sit beside the original in one database.
    /// </summary>
    public static class ProjectSnapshotIdRemapper
    {
        /// <summary>Returns a copy of <paramref name="snapshot"/> with new ids from <paramref name="newId"/>.</summary>
        public static ProjectSnapshot AssignNewIds(ProjectSnapshot snapshot, Func<Guid> newId)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            ArgumentNullException.ThrowIfNull(newId);
            Dictionary<Guid, Guid> map = [];
            Guid Map(Guid id) => map.TryGetValue(id, out Guid mapped) ? mapped : map[id] = newId();
            Guid? MapOptional(Guid? id) => id is Guid value ? (map.TryGetValue(value, out Guid mapped) ? mapped : value) : null;

            // First pass: allocate a new id for every row, so references in any order resolve.
            Map(snapshot.Project.ProjectId);
            foreach (Guid id in snapshot.Assets.Select(a => a.AssetId)
                .Concat(snapshot.EncodeProfiles.Select(p => p.EncodeProfileId))
                .Concat(snapshot.Titles.Select(t => t.TitleId))
                .Concat(snapshot.Segments.Select(s => s.TitleSegmentId))
                .Concat(snapshot.Chapters.Select(c => c.ChapterId))
                .Concat(snapshot.AudioTracks.Select(a => a.AudioTrackId))
                .Concat(snapshot.SubtitleTracks.Select(s => s.SubtitleTrackId))
                .Concat(snapshot.Menus.Select(m => m.MenuId))
                .Concat(snapshot.MenuPages.Select(p => p.MenuPageId))
                .Concat(snapshot.MenuElements.Select(e => e.MenuElementId)))
            {
                Map(id);
            }

            Guid projectId = map[snapshot.Project.ProjectId];
            return new ProjectSnapshot
            {
                Project = snapshot.Project with
                {
                    ProjectId = projectId,
                    FirstPlayMenuId = MapOptional(snapshot.Project.FirstPlayMenuId),
                    TopMenuId = MapOptional(snapshot.Project.TopMenuId),
                },
                Assets = [.. snapshot.Assets.Select(a => a with { AssetId = map[a.AssetId], ProjectId = projectId })],
                EncodeProfiles = [.. snapshot.EncodeProfiles.Select(p => p with { EncodeProfileId = map[p.EncodeProfileId], ProjectId = projectId })],
                Titles = [.. snapshot.Titles.Select(t => t with
                {
                    TitleId = map[t.TitleId],
                    ProjectId = projectId,
                    EncodeProfileId = MapOptional(t.EncodeProfileId),
                    EndActionJson = RemapAction(t.EndActionJson, map) ?? t.EndActionJson,
                })],
                Segments = [.. snapshot.Segments.Select(s => s with
                {
                    TitleSegmentId = map[s.TitleSegmentId],
                    TitleId = MapOptional(s.TitleId)!.Value,
                    AssetId = MapOptional(s.AssetId),
                })],
                Chapters = [.. snapshot.Chapters.Select(c => c with { ChapterId = map[c.ChapterId], TitleId = MapOptional(c.TitleId)!.Value })],
                AudioTracks = [.. snapshot.AudioTracks.Select(a => a with
                {
                    AudioTrackId = map[a.AudioTrackId],
                    TitleId = MapOptional(a.TitleId)!.Value,
                    AssetId = MapOptional(a.AssetId),
                })],
                SubtitleTracks = [.. snapshot.SubtitleTracks.Select(s => s with
                {
                    SubtitleTrackId = map[s.SubtitleTrackId],
                    TitleId = MapOptional(s.TitleId)!.Value,
                    AssetId = MapOptional(s.AssetId)!.Value,
                })],
                Menus = [.. snapshot.Menus.Select(m => m with
                {
                    MenuId = map[m.MenuId],
                    ProjectId = projectId,
                    BackgroundAssetId = MapOptional(m.BackgroundAssetId),
                    MusicAssetId = MapOptional(m.MusicAssetId),
                })],
                MenuPages = [.. snapshot.MenuPages.Select(p => p with
                {
                    MenuPageId = map[p.MenuPageId],
                    MenuId = MapOptional(p.MenuId)!.Value,
                    BackgroundAssetId = MapOptional(p.BackgroundAssetId),
                    DefaultElementId = MapOptional(p.DefaultElementId),
                })],
                MenuElements = [.. snapshot.MenuElements.Select(e => e with
                {
                    MenuElementId = map[e.MenuElementId],
                    MenuPageId = MapOptional(e.MenuPageId)!.Value,
                    NormalAssetId = MapOptional(e.NormalAssetId),
                    SelectedAssetId = MapOptional(e.SelectedAssetId),
                    ActivatedAssetId = MapOptional(e.ActivatedAssetId),
                    UpElementId = MapOptional(e.UpElementId),
                    DownElementId = MapOptional(e.DownElementId),
                    LeftElementId = MapOptional(e.LeftElementId),
                    RightElementId = MapOptional(e.RightElementId),
                    ActionJson = RemapAction(e.ActionJson, map),
                })],
            };
        }

        private static string? RemapAction(string? json, Dictionary<Guid, Guid> map)
        {
            if (string.IsNullOrWhiteSpace(json) || JsonNode.Parse(json) is not JsonObject action)
            {
                return json;
            }

            foreach (string key in new[] { "title", "menu" })
            {
                if (action[key] is JsonValue value && value.TryGetValue(out string? text)
                    && Guid.TryParse(text, out Guid id) && map.TryGetValue(id, out Guid mapped))
                {
                    action[key] = mapped.ToString();
                }
            }

            return action.ToJsonString();
        }
    }
}
