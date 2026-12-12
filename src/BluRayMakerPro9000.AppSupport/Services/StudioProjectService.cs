using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.AppSupport.Safety;
using BluRayMakerPro9000.Data.Postgres.Connection;
using BluRayMakerPro9000.Data.Postgres.Export;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.AppSupport.Services
{
    /// <summary>
    /// The project operations the CLI verbs and the GUI share: create and list projects, register assets, add titles and
    /// chapters (validated before storing), edit and delete titles, chapters, assets and the project settings, validate,
    /// export and import.
    /// </summary>
    public sealed class StudioProjectService
    {
        private readonly ProjectRepository _projects;
        private readonly AssetRepository _assets;
        private readonly TitleRepository _titles;
        private readonly ChapterRepository _chapters;
        private readonly ProjectSnapshotReader _snapshots;
        private readonly ProjectImporter _importer;
        private readonly StudioDatabaseConnectionFactory _connection;
        private readonly IStudioFileSystem _files;
        private readonly ReadOnlyRootGuard _guard;
        private readonly TimeProvider _clock;

        /// <summary>Creates the service.</summary>
        public StudioProjectService(
            ProjectRepository projects,
            AssetRepository assets,
            TitleRepository titles,
            ChapterRepository chapters,
            ProjectSnapshotReader snapshots,
            ProjectImporter importer,
            StudioDatabaseConnectionFactory connection,
            IStudioFileSystem files,
            ReadOnlyRootGuard guard,
            TimeProvider clock)
        {
            _projects = projects ?? throw new ArgumentNullException(nameof(projects));
            _assets = assets ?? throw new ArgumentNullException(nameof(assets));
            _titles = titles ?? throw new ArgumentNullException(nameof(titles));
            _chapters = chapters ?? throw new ArgumentNullException(nameof(chapters));
            _snapshots = snapshots ?? throw new ArgumentNullException(nameof(snapshots));
            _importer = importer ?? throw new ArgumentNullException(nameof(importer));
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
            _files = files ?? throw new ArgumentNullException(nameof(files));
            _guard = guard ?? throw new ArgumentNullException(nameof(guard));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <summary>Creates a project.</summary>
        /// <exception cref="StudioCommandException">The slug is taken.</exception>
        public async Task<Project> CreateProjectAsync(string slug, string displayName, string? discTitle, CancellationToken cancellationToken)
        {
            ProjectSlug.Require(slug);
            if (await _projects.GetBySlugAsync(slug, cancellationToken).ConfigureAwait(false) is not null)
            {
                throw new StudioCommandException($"Project '{slug}' already exists.");
            }

            return await _projects.AddAsync(
                new Project { ProjectId = Guid.Empty, Slug = slug, DisplayName = displayName, DiscTitle = discTitle ?? displayName },
                cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists projects.</summary>
        public Task<List<Project>> ListProjectsAsync(bool includeArchived, CancellationToken cancellationToken)
        {
            return _projects.ListAsync(includeArchived, cancellationToken);
        }

        /// <summary>Loads a whole project.</summary>
        /// <exception cref="StudioCommandException">There is no such project.</exception>
        public async Task<ProjectSnapshot> GetSnapshotAsync(string slug, CancellationToken cancellationToken)
        {
            return await _snapshots.LoadAsync(slug, cancellationToken).ConfigureAwait(false)
                ?? throw new StudioCommandException($"Project '{slug}' does not exist (bdmaker project list).");
        }

        /// <summary>Validates a whole project.</summary>
        public async Task<ValidationReport> ValidateAsync(string slug, CancellationToken cancellationToken)
        {
            return ProjectValidator.Validate(await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false));
        }

        /// <summary>
        /// Registers an asset by path. The file's size and last write time are read (metadata only; the file is never
        /// opened or written); a path under a read-only root is marked as a read-only source.
        /// </summary>
        /// <exception cref="StudioCommandException">The project or the file does not exist.</exception>
        public async Task<Asset> AddAssetAsync(
            string slug, AssetKind kind, string sourcePath, string? displayName, RightsStatus rights, string? notes, CancellationToken cancellationToken)
        {
            Project project = await RequireProjectAsync(slug, cancellationToken).ConfigureAwait(false);
            string fullPath = Path.GetFullPath(sourcePath);
            if (!_files.FileExists(fullPath))
            {
                throw new StudioCommandException($"Source file '{fullPath}' does not exist.");
            }

            (long size, DateTimeOffset lastWrite) = _files.GetFileInfo(fullPath);
            return await _assets.AddAsync(
                new Asset
                {
                    AssetId = Guid.Empty,
                    ProjectId = project.ProjectId,
                    AssetKind = kind,
                    DisplayName = displayName ?? Path.GetFileName(fullPath),
                    SourcePath = fullPath.Replace('\\', '/'),
                    IsReadOnlySource = _guard.IsReadOnly(fullPath),
                    SizeBytes = size,
                    LastWriteDateTime = lastWrite,
                    RightsStatus = rights,
                    Notes = notes,
                },
                cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists a project's assets.</summary>
        public async Task<List<Asset>> ListAssetsAsync(string slug, CancellationToken cancellationToken)
        {
            Project project = await RequireProjectAsync(slug, cancellationToken).ConfigureAwait(false);
            return await _assets.ListAsync(project.ProjectId, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Adds a title and, when an asset is named, its first source-range segment.</summary>
        public async Task<TitleSummary> AddTitleAsync(string slug, NewTitleRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            Asset? asset = request.Asset is null ? null : ResolveAsset(snapshot, request.Asset);
            if (request.SourceStart is { } start && request.SourceEnd is { } end && end <= start)
            {
                throw new StudioValidationException([ValidationIssue.Error("segment.empty-range", request.DisplayName, $"the range ends ({end}) at or before it starts ({start}).")]);
            }

            int sortOrder = request.SortOrder ?? (snapshot.Titles.Count == 0 ? 1 : snapshot.Titles.Max(t => t.SortOrder) + 1);
            Title title = await _titles.AddAsync(
                new Title
                {
                    TitleId = Guid.Empty,
                    ProjectId = snapshot.Project.ProjectId,
                    TitleKind = request.TitleKind,
                    DisplayName = request.DisplayName,
                    ProductionNumber = request.ProductionNumber,
                    ReleaseYear = request.ReleaseYear,
                    SortOrder = sortOrder,
                },
                cancellationToken).ConfigureAwait(false);
            List<TitleSegment> segments = [];
            if (asset is not null)
            {
                segments.Add(await _titles.AddSegmentAsync(
                    new TitleSegment
                    {
                        TitleSegmentId = Guid.Empty,
                        TitleId = title.TitleId,
                        SortOrder = 1,
                        AssetId = asset.AssetId,
                        SourceStart = request.SourceStart ?? Timecode.Zero,
                        SourceEnd = request.SourceEnd,
                    },
                    cancellationToken).ConfigureAwait(false));
            }

            return new TitleSummary(title, TitleTimeline.GetDuration(segments), segments.Count, 0);
        }

        /// <summary>Lists a project's titles with their durations.</summary>
        public async Task<IReadOnlyList<TitleSummary>> ListTitlesAsync(string slug, CancellationToken cancellationToken)
        {
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            return [.. snapshot.Titles.OrderBy(t => t.SortOrder).ThenBy(t => t.TitleId).Select(t => Summarize(snapshot, t))];
        }

        /// <summary>
        /// Adds a chapter after checking the title's chapters with it (numbering, order, inside the title's duration).
        /// </summary>
        /// <returns>The stored chapter and the warnings that remain (for example "duration unknown").</returns>
        /// <exception cref="StudioValidationException">The chapter would make the title invalid; nothing was stored.</exception>
        public async Task<(Chapter Chapter, IReadOnlyList<ValidationIssue> Warnings)> AddChapterAsync(
            string slug, string titleReference, string chapterName, Timecode start, int? chapterNumber, Timecode? thumbnail, CancellationToken cancellationToken)
        {
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            Title title = ResolveTitle(snapshot, titleReference);
            List<Chapter> existing = [.. snapshot.Chapters.Where(c => c.TitleId == title.TitleId)];
            Chapter candidate = new()
            {
                ChapterId = Guid.Empty,
                TitleId = title.TitleId,
                ChapterNumber = chapterNumber ?? (existing.Count == 0 ? 1 : existing.Max(c => c.ChapterNumber) + 1),
                ChapterName = chapterName,
                Start = start,
                Thumbnail = thumbnail,
            };
            Timecode? duration = TitleTimeline.GetDuration(snapshot.Segments.Where(s => s.TitleId == title.TitleId).OrderBy(s => s.SortOrder));
            IReadOnlyList<ValidationIssue> issues = ChapterRules.Check(title, [.. existing, candidate], duration);
            List<ValidationIssue> errors = [.. issues.Where(issue => issue.Severity == ValidationSeverity.Error)];
            if (errors.Count > 0)
            {
                throw new StudioValidationException(errors);
            }

            Chapter stored = await _chapters.AddAsync(candidate, cancellationToken).ConfigureAwait(false);
            return (stored, [.. issues.Where(issue => issue.Severity == ValidationSeverity.Warning)]);
        }

        /// <summary>Lists a title's chapters.</summary>
        public async Task<(Title Title, IReadOnlyList<Chapter> Chapters)> ListChaptersAsync(string slug, string titleReference, CancellationToken cancellationToken)
        {
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            Title title = ResolveTitle(snapshot, titleReference);
            return (title, [.. snapshot.Chapters.Where(c => c.TitleId == title.TitleId).OrderBy(c => c.ChapterNumber)]);
        }

        /// <summary>
        /// Saves the editable project settings: display name, disc title, capacity, safety margin, video system, region-free
        /// and the first-play and top menus. Everything else (slug, archive flag, workspace path, settings JSON) is kept as
        /// stored. Uses <see cref="Project.RowVersion"/> of <paramref name="edited"/> for the concurrency check.
        /// </summary>
        /// <exception cref="StudioValidationException">A value is invalid; nothing was stored.</exception>
        /// <exception cref="ConcurrencyConflictException">Someone else changed the project since it was read.</exception>
        public async Task<Project> UpdateProjectAsync(string slug, Project edited, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(edited);
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            Project candidate = snapshot.Project with
            {
                DisplayName = edited.DisplayName,
                DiscTitle = edited.DiscTitle,
                DiscCapacityBytes = edited.DiscCapacityBytes,
                SafetyMarginBytes = edited.SafetyMarginBytes,
                VideoSystem = edited.VideoSystem,
                IsRegionFree = edited.IsRegionFree,
                FirstPlayMenuId = edited.FirstPlayMenuId,
                TopMenuId = edited.TopMenuId,
                RowVersion = edited.RowVersion,
            };
            List<ValidationIssue> issues = [];
            RequireName(candidate.DisplayName, "project.display-name", "project", "the display name", issues);
            RequireName(candidate.DiscTitle, "project.disc-title", "project", "the disc title", issues);
            if (candidate.DiscCapacityBytes <= 0 || candidate.SafetyMarginBytes < 0 || candidate.SafetyMarginBytes >= candidate.DiscCapacityBytes)
            {
                issues.Add(ValidationIssue.Error("project.capacity", "project", "the capacity must be positive and the safety margin zero or more and smaller than it."));
            }

            foreach ((string name, Guid? menuId) in new[] { ("first-play", candidate.FirstPlayMenuId), ("top", candidate.TopMenuId) })
            {
                if (menuId is Guid id && snapshot.Menus.All(menu => menu.MenuId != id))
                {
                    issues.Add(ValidationIssue.Error("project.unknown-menu", "project", $"the {name} menu is not one of the project's menus."));
                }
            }

            ThrowIfAny(issues);
            return await _projects.UpdateAsync(candidate, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Saves a changed title (kind, names, year, order, encode profile, priority, end action, play-all, notes). The owning
        /// project cannot change. Uses <see cref="Title.RowVersion"/> for the concurrency check.
        /// </summary>
        /// <exception cref="StudioValidationException">A value is invalid or the change would make the project invalid.</exception>
        /// <exception cref="ConcurrencyConflictException">Someone else changed the title since it was read.</exception>
        public async Task<Title> UpdateTitleAsync(string slug, Title title, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(title);
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            Title stored = snapshot.Titles.FirstOrDefault(t => t.TitleId == title.TitleId)
                ?? throw new StudioCommandException($"Project '{slug}' has no title {title.TitleId}.");
            Title candidate = title with { ProjectId = stored.ProjectId };
            List<ValidationIssue> issues = [];
            string path = IssuePath.Of(candidate);
            RequireName(candidate.DisplayName, "title.display-name", path, "the display name", issues);
            if (candidate.PriorityWeight <= 0)
            {
                issues.Add(ValidationIssue.Error("title.priority-weight", path, "the priority weight must be positive."));
            }

            if (candidate.EncodeProfileId is Guid profileId && snapshot.EncodeProfiles.All(profile => profile.EncodeProfileId != profileId))
            {
                issues.Add(ValidationIssue.Error("title.unknown-encode-profile", path, "the encode profile is not one of the project's profiles."));
            }

            ThrowIfAny(issues);
            ProjectSnapshot after = snapshot with { Titles = [.. snapshot.Titles.Select(t => t.TitleId == stored.TitleId ? candidate : t)] };
            ThrowIfNewErrors(snapshot, after);
            return await _titles.UpdateAsync(candidate, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes a title with its segments, chapters and tracks. Refused when a menu button or another action still points
        /// at it.
        /// </summary>
        /// <exception cref="StudioValidationException">The project would be left with a dead navigation action.</exception>
        /// <exception cref="ConcurrencyConflictException">Someone else changed the title since it was read.</exception>
        public async Task DeleteTitleAsync(string slug, Guid titleId, int rowVersion, CancellationToken cancellationToken)
        {
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            if (snapshot.Titles.All(t => t.TitleId != titleId))
            {
                throw new StudioCommandException($"Project '{slug}' has no title {titleId}.");
            }

            ThrowIfNewErrors(
                snapshot,
                snapshot with
                {
                    Titles = [.. snapshot.Titles.Where(t => t.TitleId != titleId)],
                    Segments = [.. snapshot.Segments.Where(s => s.TitleId != titleId)],
                    Chapters = [.. snapshot.Chapters.Where(c => c.TitleId != titleId)],
                    AudioTracks = [.. snapshot.AudioTracks.Where(a => a.TitleId != titleId)],
                    SubtitleTracks = [.. snapshot.SubtitleTracks.Where(s => s.TitleId != titleId)],
                });
            await _titles.DeleteAsync(titleId, rowVersion, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Saves a changed chapter (number, name, start, thumbnail) after checking the title's chapters with it, like
        /// <see cref="AddChapterAsync"/>.
        /// </summary>
        /// <returns>The stored chapter and the warnings that remain.</returns>
        /// <exception cref="StudioValidationException">The change would make the title invalid; nothing was stored.</exception>
        public async Task<(Chapter Chapter, IReadOnlyList<ValidationIssue> Warnings)> UpdateChapterAsync(
            string slug, Chapter chapter, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(chapter);
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            Chapter stored = snapshot.Chapters.FirstOrDefault(c => c.ChapterId == chapter.ChapterId)
                ?? throw new StudioCommandException($"Project '{slug}' has no chapter {chapter.ChapterId}.");
            Title title = snapshot.Titles.First(t => t.TitleId == stored.TitleId);
            Chapter candidate = chapter with { TitleId = stored.TitleId };
            List<Chapter> all = [.. snapshot.Chapters.Where(c => c.TitleId == title.TitleId && c.ChapterId != stored.ChapterId), candidate];
            Timecode? duration = TitleTimeline.GetDuration(snapshot.Segments.Where(s => s.TitleId == title.TitleId).OrderBy(s => s.SortOrder));
            IReadOnlyList<ValidationIssue> issues = ChapterRules.Check(title, all, duration);
            ThrowIfAny([.. issues.Where(issue => issue.Severity == ValidationSeverity.Error)]);
            Chapter updated = await _chapters.UpdateAsync(candidate, cancellationToken).ConfigureAwait(false);
            return (updated, [.. issues.Where(issue => issue.Severity == ValidationSeverity.Warning)]);
        }

        /// <summary>Deletes a chapter and renumbers the title's later chapters down by one so the numbering has no gap.</summary>
        /// <exception cref="StudioCommandException">The chapter does not exist.</exception>
        public async Task DeleteChapterAsync(string slug, Guid chapterId, CancellationToken cancellationToken)
        {
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            Chapter stored = snapshot.Chapters.FirstOrDefault(c => c.ChapterId == chapterId)
                ?? throw new StudioCommandException($"Project '{slug}' has no chapter {chapterId}.");
            ThrowIfNewErrors(
                snapshot,
                snapshot with
                {
                    Chapters = [.. snapshot.Chapters.Where(c => c.ChapterId != stored.ChapterId)
                        .Select(c => c.TitleId == stored.TitleId && c.ChapterNumber > stored.ChapterNumber ? c with { ChapterNumber = c.ChapterNumber - 1 } : c)],
                });
            await _chapters.DeleteAndCloseGapAsync(chapterId, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Saves the editable asset fields: display name, rights status, rights note and notes. The path, fingerprints and
        /// probe data are kept as stored. Uses <see cref="Asset.RowVersion"/> for the concurrency check.
        /// </summary>
        /// <exception cref="StudioValidationException">The display name is empty.</exception>
        /// <exception cref="ConcurrencyConflictException">Someone else changed the asset since it was read.</exception>
        public async Task<Asset> UpdateAssetAsync(string slug, Asset edited, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(edited);
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            Asset stored = snapshot.Assets.FirstOrDefault(a => a.AssetId == edited.AssetId)
                ?? throw new StudioCommandException($"Project '{slug}' has no asset {edited.AssetId}.");
            Asset candidate = stored with
            {
                DisplayName = edited.DisplayName,
                RightsStatus = edited.RightsStatus,
                RightsNote = edited.RightsNote,
                Notes = edited.Notes,
                RowVersion = edited.RowVersion,
            };
            List<ValidationIssue> issues = [];
            RequireName(candidate.DisplayName, "asset.display-name", $"asset '{stored.DisplayName}'", "the display name", issues);
            ThrowIfAny(issues);
            ThrowIfNewErrors(snapshot, snapshot with { Assets = [.. snapshot.Assets.Select(a => a.AssetId == stored.AssetId ? candidate : a)] });
            return await _assets.UpdateAsync(candidate, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes an asset record (never the source file). Refused with a message naming the users when a title segment,
        /// track or menu still uses it.
        /// </summary>
        /// <exception cref="StudioCommandException">The asset does not exist or is still in use.</exception>
        /// <exception cref="ConcurrencyConflictException">Someone else changed the asset since it was read.</exception>
        public async Task DeleteAssetAsync(string slug, Guid assetId, int rowVersion, CancellationToken cancellationToken)
        {
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            Asset stored = snapshot.Assets.FirstOrDefault(a => a.AssetId == assetId)
                ?? throw new StudioCommandException($"Project '{slug}' has no asset {assetId}.");
            List<string> users = [];
            users.AddRange(snapshot.Segments.Where(s => s.AssetId == assetId).Select(s => $"title segment of '{TitleName(snapshot, s.TitleId)}'"));
            users.AddRange(snapshot.AudioTracks.Where(a => a.AssetId == assetId).Select(a => $"audio track of '{TitleName(snapshot, a.TitleId)}'"));
            users.AddRange(snapshot.SubtitleTracks.Where(s => s.AssetId == assetId).Select(s => $"subtitle track of '{TitleName(snapshot, s.TitleId)}'"));
            users.AddRange(snapshot.Menus.Where(m => m.BackgroundAssetId == assetId || m.MusicAssetId == assetId).Select(m => $"menu '{m.MenuName}'"));
            foreach (MenuPage page in snapshot.MenuPages.Where(p => p.BackgroundAssetId == assetId))
            {
                users.Add($"page {page.PageNumber} of menu '{snapshot.Menus.First(m => m.MenuId == page.MenuId).MenuName}'");
            }

            foreach (MenuElement element in snapshot.MenuElements.Where(e => e.NormalAssetId == assetId || e.SelectedAssetId == assetId || e.ActivatedAssetId == assetId))
            {
                users.Add($"element '{element.ElementName}' of a menu page");
            }

            if (users.Count > 0)
            {
                throw new StudioCommandException($"Asset '{stored.DisplayName}' is still used by {string.Join(", ", users.Distinct())}; remove those references first.");
            }

            await _assets.DeleteAsync(assetId, rowVersion, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Writes the project's deterministic export to <paramref name="path"/> and a provenance sidecar
        /// (<c>&lt;path&gt;.provenance.json</c>) naming the record, its version and the export's hash.
        /// </summary>
        /// <exception cref="ReadOnlySourceException">The path is under a read-only media root.</exception>
        public async Task<ProjectExportResult> ExportAsync(string slug, string path, CancellationToken cancellationToken)
        {
            string fullPath = Path.GetFullPath(path);
            _guard.EnsureWritable(fullPath);
            ProjectSnapshot snapshot = await GetSnapshotAsync(slug, cancellationToken).ConfigureAwait(false);
            string json = ProjectJsonWriter.Write(snapshot);
            string sha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
            bool changed = !_files.FileExists(fullPath) || await _files.ReadTextAsync(fullPath, cancellationToken).ConfigureAwait(false) != json;
            if (changed)
            {
                await _files.WriteTextAtomicallyAsync(fullPath, json, cancellationToken).ConfigureAwait(false);
            }

            string provenancePath = fullPath + ".provenance.json";
            JsonObject provenance = new()
            {
                ["export"] = new JsonObject
                {
                    ["file"] = Path.GetFileName(fullPath),
                    ["sha256"] = sha256,
                    ["format"] = ProjectExportFormat.FormatName,
                    ["schemaVersion"] = ProjectExportFormat.SchemaVersion,
                },
                ["exportedAt"] = _clock.GetUtcNow().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
                ["record"] = new JsonObject
                {
                    ["projectId"] = snapshot.Project.ProjectId.ToString(),
                    ["slug"] = snapshot.Project.Slug,
                    ["rowVersion"] = snapshot.Project.RowVersion,
                    ["modifiedBy"] = snapshot.Project.Audit?.ModifiedBy,
                    ["modifiedDate"] = snapshot.Project.Audit?.ModifiedDate.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
                },
                ["sourceOfTruth"] = ProjectExportFormat.SourceOfTruth,
                ["source"] = _connection.Description,
            };
            await _files.WriteTextAtomicallyAsync(provenancePath, CanonicalJson.Write(provenance), cancellationToken).ConfigureAwait(false);
            return new ProjectExportResult(slug, fullPath, provenancePath, sha256, changed);
        }

        /// <summary>Imports an export file into a new or empty project.</summary>
        public async Task<ProjectImportResult> ImportAsync(string path, string? targetSlug, bool assignNewIds, CancellationToken cancellationToken)
        {
            string fullPath = Path.GetFullPath(path);
            if (!_files.FileExists(fullPath))
            {
                throw new StudioCommandException($"Export file '{fullPath}' does not exist.");
            }

            ProjectSnapshot snapshot = ProjectJsonReader.Read(await _files.ReadTextAsync(fullPath, cancellationToken).ConfigureAwait(false));
            return await _importer.ImportAsync(
                snapshot, new ProjectImportOptions { TargetSlug = targetSlug, AssignNewIds = assignNewIds }, Guid.NewGuid, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Finds a title by id, production number or display name (case-insensitive).</summary>
        /// <exception cref="StudioCommandException">No title, or more than one, matches.</exception>
        public static Title ResolveTitle(ProjectSnapshot snapshot, string reference)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            List<Title> matches = Guid.TryParse(reference, out Guid id)
                ? [.. snapshot.Titles.Where(t => t.TitleId == id)]
                : [.. snapshot.Titles.Where(t => string.Equals(t.ProductionNumber, reference, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(t.DisplayName, reference, StringComparison.OrdinalIgnoreCase))];
            return matches.Count switch
            {
                1 => matches[0],
                0 => throw new StudioCommandException($"Project '{snapshot.Project.Slug}' has no title '{reference}' (bdmaker title list --project {snapshot.Project.Slug})."),
                _ => throw new StudioCommandException($"'{reference}' matches {matches.Count} titles; use the title id."),
            };
        }

        /// <summary>Finds an asset by id, source path or display name (case-insensitive).</summary>
        /// <exception cref="StudioCommandException">No asset, or more than one, matches.</exception>
        public static Asset ResolveAsset(ProjectSnapshot snapshot, string reference)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            string normalized = reference.Replace('\\', '/');
            List<Asset> matches = Guid.TryParse(reference, out Guid id)
                ? [.. snapshot.Assets.Where(a => a.AssetId == id)]
                : [.. snapshot.Assets.Where(a => string.Equals(a.SourcePath, normalized, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(a.DisplayName, reference, StringComparison.OrdinalIgnoreCase))];
            return matches.Count switch
            {
                1 => matches[0],
                0 => throw new StudioCommandException($"Project '{snapshot.Project.Slug}' has no asset '{reference}' (bdmaker asset list --project {snapshot.Project.Slug})."),
                _ => throw new StudioCommandException($"'{reference}' matches {matches.Count} assets; use the asset id."),
            };
        }

        private static string TitleName(ProjectSnapshot snapshot, Guid titleId)
        {
            return snapshot.Titles.FirstOrDefault(t => t.TitleId == titleId)?.DisplayName ?? titleId.ToString();
        }

        private static void RequireName(string value, string code, string path, string what, List<ValidationIssue> issues)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                issues.Add(ValidationIssue.Error(code, path, $"{what} must not be empty."));
            }
        }

        private static void ThrowIfAny(IReadOnlyList<ValidationIssue> issues)
        {
            if (issues.Count > 0)
            {
                throw new StudioValidationException(issues);
            }
        }

        /// <summary>Refuses an edit that makes the project report an error it did not report before.</summary>
        private static void ThrowIfNewErrors(ProjectSnapshot before, ProjectSnapshot after)
        {
            HashSet<ValidationIssue> existing = [.. ProjectValidator.Validate(before).Errors];
            ThrowIfAny([.. ProjectValidator.Validate(after).Errors.Where(issue => !existing.Contains(issue)).Distinct()]);
        }

        private static TitleSummary Summarize(ProjectSnapshot snapshot, Title title)
        {
            List<TitleSegment> segments = [.. snapshot.Segments.Where(s => s.TitleId == title.TitleId).OrderBy(s => s.SortOrder)];
            return new TitleSummary(title, TitleTimeline.GetDuration(segments), segments.Count, snapshot.Chapters.Count(c => c.TitleId == title.TitleId));
        }

        private async Task<Project> RequireProjectAsync(string slug, CancellationToken cancellationToken)
        {
            return await _projects.GetBySlugAsync(slug, cancellationToken).ConfigureAwait(false)
                ?? throw new StudioCommandException($"Project '{slug}' does not exist (bdmaker project list).");
        }
    }
}
