using System.Data.Common;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;
using Dapper;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Stores projects (table <c>project</c>). Updates and deletes are guarded by <c>row_version</c>.
    /// </summary>
    public sealed class ProjectRepository : StudioRepositoryBase
    {
        internal const string Columns =
            "project_id, slug, display_name, disc_title, disc_capacity_bytes, safety_margin_bytes, video_system, is_region_free, "
            + "first_play_menu_id, top_menu_id, media_workspace_path, settings::text AS settings, row_version, is_archived, "
            + "created_by, created_date, modified_by, modified_date";

        /// <summary>Creates the repository.</summary>
        public ProjectRepository(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Adds a project. An empty <see cref="Project.ProjectId"/> lets the database generate the id.</summary>
        /// <returns>The stored project, with its id, version and audit columns.</returns>
        public async Task<Project> AddAsync(Project project, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertAsync(connection, null, project, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Finds a project by slug.</summary>
        public Task<Project?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        {
            return QuerySingleOrDefaultAsync($"SELECT {Columns} FROM project WHERE slug = @Slug", new { Slug = slug }, Map, cancellationToken);
        }

        /// <summary>Finds a project by id.</summary>
        public Task<Project?> GetByIdAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QuerySingleOrDefaultAsync($"SELECT {Columns} FROM project WHERE project_id = @ProjectId", new { ProjectId = projectId }, Map, cancellationToken);
        }

        /// <summary>Lists projects by slug.</summary>
        public Task<List<Project>> ListAsync(bool includeArchived, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {Columns} FROM project WHERE @IncludeArchived OR NOT is_archived ORDER BY slug",
                new { IncludeArchived = includeArchived },
                Map,
                cancellationToken);
        }

        /// <summary>Saves a changed project if nobody changed it since <see cref="Project.RowVersion"/> was read.</summary>
        /// <exception cref="ConcurrencyConflictException">Someone else changed it.</exception>
        /// <exception cref="StudioRecordNotFoundException">It no longer exists.</exception>
        public async Task<Project> UpdateAsync(Project project, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(project);
            Project? updated = await QuerySingleOrDefaultAsync(
                "UPDATE project SET slug = @Slug, display_name = @DisplayName, disc_title = @DiscTitle, "
                + "disc_capacity_bytes = @DiscCapacityBytes, safety_margin_bytes = @SafetyMarginBytes, video_system = @VideoSystem, "
                + "is_region_free = @IsRegionFree, first_play_menu_id = @FirstPlayMenuId, top_menu_id = @TopMenuId, "
                + "media_workspace_path = @MediaWorkspacePath, settings = CAST(@SettingsJson AS jsonb), is_archived = @IsArchived "
                + $"WHERE project_id = @ProjectId AND row_version = @RowVersion RETURNING {Columns}",
                Parameters(project),
                Map,
                cancellationToken).ConfigureAwait(false);
            if (updated is null)
            {
                await ThrowConflictOrNotFoundAsync("project", "project_id", project.ProjectId, project.RowVersion, cancellationToken).ConfigureAwait(false);
            }

            return updated!;
        }

        /// <summary>Deletes a project and everything in it (cascade), if unchanged since <paramref name="rowVersion"/>.</summary>
        public async Task DeleteAsync(Guid projectId, int rowVersion, CancellationToken cancellationToken)
        {
            int deleted = await ExecuteAsync(
                "DELETE FROM project WHERE project_id = @ProjectId AND row_version = @RowVersion",
                new { ProjectId = projectId, RowVersion = rowVersion },
                cancellationToken).ConfigureAwait(false);
            if (deleted == 0)
            {
                await ThrowConflictOrNotFoundAsync("project", "project_id", projectId, rowVersion, cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>Returns whether the project has no assets, profiles, titles or menus (an import may fill it).</summary>
        public async Task<bool> IsEmptyAsync(Guid projectId, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await IsEmptyAsync(connection, null, projectId, cancellationToken).ConfigureAwait(false);
        }

        internal static Task<bool> IsEmptyAsync(DbConnection connection, DbTransaction? transaction, Guid projectId, CancellationToken cancellationToken)
        {
            return connection.ExecuteScalarAsync<bool>(new CommandDefinition(
                "SELECT NOT EXISTS (SELECT 1 FROM asset WHERE project_id = @ProjectId) "
                + "AND NOT EXISTS (SELECT 1 FROM encode_profile WHERE project_id = @ProjectId) "
                + "AND NOT EXISTS (SELECT 1 FROM title WHERE project_id = @ProjectId) "
                + "AND NOT EXISTS (SELECT 1 FROM menu WHERE project_id = @ProjectId)",
                new { ProjectId = projectId },
                transaction,
                cancellationToken: cancellationToken));
        }

        internal static async Task<Project> InsertAsync(DbConnection connection, DbTransaction? transaction, Project project, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(project);
            ProjectSlug.Require(project.Slug);
            Project? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO project (project_id, slug, display_name, disc_title, disc_capacity_bytes, safety_margin_bytes, video_system, "
                + "is_region_free, first_play_menu_id, top_menu_id, media_workspace_path, settings, is_archived) "
                + "VALUES (coalesce(@Id, gen_random_uuid()), @Slug, @DisplayName, @DiscTitle, @DiscCapacityBytes, @SafetyMarginBytes, "
                + "@VideoSystem, @IsRegionFree, @FirstPlayMenuId, @TopMenuId, @MediaWorkspacePath, CAST(@SettingsJson AS jsonb), @IsArchived) "
                + $"RETURNING {Columns}",
                Parameters(project),
                Map,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static Project Map(StudioRow row)
        {
            return new Project
            {
                ProjectId = row.Guid("project_id"),
                Slug = row.String("slug"),
                DisplayName = row.String("display_name"),
                DiscTitle = row.String("disc_title"),
                DiscCapacityBytes = row.Int64("disc_capacity_bytes"),
                SafetyMarginBytes = row.Int64("safety_margin_bytes"),
                VideoSystem = row.Enum<VideoSystem>("video_system"),
                IsRegionFree = row.Boolean("is_region_free"),
                FirstPlayMenuId = row.NullableGuid("first_play_menu_id"),
                TopMenuId = row.NullableGuid("top_menu_id"),
                MediaWorkspacePath = row.NullableString("media_workspace_path"),
                SettingsJson = row.String("settings"),
                RowVersion = row.Int32("row_version"),
                IsArchived = row.Boolean("is_archived"),
                Audit = row.Audit(),
            };
        }

        private static object Parameters(Project project)
        {
            return new
            {
                Id = IdOrNull(project.ProjectId),
                project.ProjectId,
                project.Slug,
                project.DisplayName,
                project.DiscTitle,
                project.DiscCapacityBytes,
                project.SafetyMarginBytes,
                VideoSystem = StudioEnumNames.ToName(project.VideoSystem),
                project.IsRegionFree,
                project.FirstPlayMenuId,
                project.TopMenuId,
                project.MediaWorkspacePath,
                project.SettingsJson,
                project.IsArchived,
                project.RowVersion,
            };
        }
    }
}
