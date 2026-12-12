using System.Data.Common;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;
using Dapper;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// Stores a project snapshot in one transaction, either as a new project or into an existing project that is still
    /// empty. It never overwrites a project that has content.
    /// </summary>
    public sealed class ProjectImporter : StudioRepositoryBase
    {
        /// <summary>Creates the importer.</summary>
        public ProjectImporter(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Imports <paramref name="snapshot"/>.</summary>
        /// <param name="snapshot">The project to store.</param>
        /// <param name="options">Target slug and id handling.</param>
        /// <param name="newId">Supplies new ids when <see cref="ProjectImportOptions.AssignNewIds"/> is set.</param>
        /// <param name="cancellationToken">Cancels the import (the transaction rolls back).</param>
        /// <exception cref="ProjectImportException">The target project already has content.</exception>
        public async Task<ProjectImportResult> ImportAsync(
            ProjectSnapshot snapshot,
            ProjectImportOptions options,
            Func<Guid> newId,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(newId);
            ProjectSnapshot source = options.AssignNewIds ? ProjectSnapshotIdRemapper.AssignNewIds(snapshot, newId) : snapshot;
            string slug = ProjectSlug.Require(options.TargetSlug ?? source.Project.Slug);

            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await ExecuteInTransactionAsync(
                connection,
                (c, tx, ct) => ImportInTransactionAsync(c, tx, source, slug, ct),
                cancellationToken).ConfigureAwait(false);
        }

        private static async Task<ProjectImportResult> ImportInTransactionAsync(
            DbConnection connection,
            DbTransaction transaction,
            ProjectSnapshot source,
            string slug,
            CancellationToken cancellationToken)
        {
            Project? existing = await QuerySingleOrDefaultAsync(
                connection, transaction, $"SELECT {ProjectRepository.Columns} FROM project WHERE slug = @Slug FOR UPDATE", new { Slug = slug }, ProjectRepository.Map, cancellationToken)
                .ConfigureAwait(false);
            Guid projectId;
            if (existing is null)
            {
                Project inserted = await ProjectRepository.InsertAsync(
                    connection, transaction, source.Project with { Slug = slug, FirstPlayMenuId = null, TopMenuId = null }, cancellationToken).ConfigureAwait(false);
                projectId = inserted.ProjectId;
            }
            else
            {
                if (!await ProjectRepository.IsEmptyAsync(connection, transaction, existing.ProjectId, cancellationToken).ConfigureAwait(false))
                {
                    throw new ProjectImportException(
                        $"Project '{slug}' already has content; import only fills a new or empty project. Import under another slug instead.");
                }

                projectId = existing.ProjectId;
                await connection.ExecuteAsync(new CommandDefinition(
                    "UPDATE project SET display_name = @DisplayName, disc_title = @DiscTitle, disc_capacity_bytes = @DiscCapacityBytes, "
                    + "safety_margin_bytes = @SafetyMarginBytes, video_system = @VideoSystem, is_region_free = @IsRegionFree, "
                    + "media_workspace_path = @MediaWorkspacePath, settings = CAST(@SettingsJson AS jsonb) WHERE project_id = @ProjectId",
                    new
                    {
                        source.Project.DisplayName,
                        source.Project.DiscTitle,
                        source.Project.DiscCapacityBytes,
                        source.Project.SafetyMarginBytes,
                        VideoSystem = StudioEnumNames.ToName(source.Project.VideoSystem),
                        source.Project.IsRegionFree,
                        source.Project.MediaWorkspacePath,
                        source.Project.SettingsJson,
                        ProjectId = projectId,
                    },
                    transaction,
                    cancellationToken: cancellationToken)).ConfigureAwait(false);
            }

            Dictionary<string, int> counts = new(StringComparer.Ordinal) { ["project"] = 1 };
            await InsertAllAsync(counts, "asset", source.Assets, a => AssetRepository.InsertAsync(connection, transaction, a with { ProjectId = projectId }, cancellationToken)).ConfigureAwait(false);
            await InsertAllAsync(counts, "encode_profile", source.EncodeProfiles, p => EncodeProfileRepository.InsertAsync(connection, transaction, p with { ProjectId = projectId }, cancellationToken)).ConfigureAwait(false);
            await InsertAllAsync(counts, "title", source.Titles, t => TitleRepository.InsertAsync(connection, transaction, t with { ProjectId = projectId }, cancellationToken)).ConfigureAwait(false);
            await InsertAllAsync(counts, "title_segment", source.Segments, s => TitleRepository.InsertSegmentAsync(connection, transaction, s, cancellationToken)).ConfigureAwait(false);
            await InsertAllAsync(counts, "chapter", source.Chapters, c => ChapterRepository.InsertAsync(connection, transaction, c, cancellationToken)).ConfigureAwait(false);
            await InsertAllAsync(counts, "audio_track", source.AudioTracks, a => AudioTrackRepository.InsertAsync(connection, transaction, a, cancellationToken)).ConfigureAwait(false);
            await InsertAllAsync(counts, "subtitle_track", source.SubtitleTracks, s => SubtitleTrackRepository.InsertAsync(connection, transaction, s, cancellationToken)).ConfigureAwait(false);
            await InsertAllAsync(counts, "menu", source.Menus, m => MenuRepository.InsertMenuAsync(connection, transaction, m with { ProjectId = projectId }, cancellationToken)).ConfigureAwait(false);

            // menu_page.default_element_id is a deferred foreign key: pages may name elements inserted after them.
            await InsertAllAsync(counts, "menu_page", source.MenuPages, p => MenuRepository.InsertPageAsync(connection, transaction, p, cancellationToken)).ConfigureAwait(false);
            await InsertAllAsync(counts, "menu_element", source.MenuElements, e => MenuRepository.InsertElementAsync(connection, transaction, e, cancellationToken)).ConfigureAwait(false);

            if (source.Project.FirstPlayMenuId is not null || source.Project.TopMenuId is not null)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    "UPDATE project SET first_play_menu_id = @FirstPlayMenuId, top_menu_id = @TopMenuId WHERE project_id = @ProjectId",
                    new { source.Project.FirstPlayMenuId, source.Project.TopMenuId, ProjectId = projectId },
                    transaction,
                    cancellationToken: cancellationToken)).ConfigureAwait(false);
            }

            return new ProjectImportResult { ProjectId = projectId, Slug = slug, CreatedProject = existing is null, RowCounts = counts };
        }

        private static async Task InsertAllAsync<T>(Dictionary<string, int> counts, string table, IEnumerable<T> rows, Func<T, Task> insert)
        {
            int count = 0;
            foreach (T row in rows)
            {
                await insert(row).ConfigureAwait(false);
                count++;
            }

            counts[table] = count;
        }
    }
}
