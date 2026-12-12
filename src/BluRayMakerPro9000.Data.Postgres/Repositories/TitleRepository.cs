using System.Data.Common;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Stores titles (table <c>title</c>, guarded by <c>row_version</c>) and their segments (table <c>title_segment</c>).
    /// </summary>
    public sealed class TitleRepository : StudioRepositoryBase
    {
        internal const string Columns =
            "title_id, project_id, title_kind, production_number, display_name, release_year, sort_order, encode_profile_id, "
            + "priority_weight, end_action::text AS end_action, is_in_play_all, notes, row_version, created_by, created_date, modified_by, modified_date";

        internal const string SegmentColumns =
            "title_segment_id, title_id, sort_order, segment_kind, asset_id, source_start_ms, source_end_ms, duration_ms, "
            + "settings::text AS settings, created_by, created_date, modified_by, modified_date";

        /// <summary>Creates the repository.</summary>
        public TitleRepository(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Adds a title. An empty id lets the database generate it.</summary>
        public async Task<Title> AddAsync(Title title, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertAsync(connection, null, title, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Finds a title by id.</summary>
        public Task<Title?> GetAsync(Guid titleId, CancellationToken cancellationToken)
        {
            return QuerySingleOrDefaultAsync($"SELECT {Columns} FROM title WHERE title_id = @TitleId", new { TitleId = titleId }, Map, cancellationToken);
        }

        /// <summary>Lists a project's titles in sort order.</summary>
        public Task<List<Title>> ListAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {Columns} FROM title WHERE project_id = @ProjectId ORDER BY sort_order, title_id",
                new { ProjectId = projectId },
                Map,
                cancellationToken);
        }

        /// <summary>Saves a changed title if unchanged since its <see cref="Title.RowVersion"/>.</summary>
        /// <exception cref="ConcurrencyConflictException">Someone else changed it.</exception>
        public async Task<Title> UpdateAsync(Title title, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(title);
            Title? updated = await QuerySingleOrDefaultAsync(
                "UPDATE title SET title_kind = @TitleKind, production_number = @ProductionNumber, display_name = @DisplayName, "
                + "release_year = @ReleaseYear, sort_order = @SortOrder, encode_profile_id = @EncodeProfileId, priority_weight = @PriorityWeight, "
                + "end_action = CAST(@EndActionJson AS jsonb), is_in_play_all = @IsInPlayAll, notes = @Notes "
                + $"WHERE title_id = @TitleId AND row_version = @RowVersion RETURNING {Columns}",
                Parameters(title),
                Map,
                cancellationToken).ConfigureAwait(false);
            if (updated is null)
            {
                await ThrowConflictOrNotFoundAsync("title", "title_id", title.TitleId, title.RowVersion, cancellationToken).ConfigureAwait(false);
            }

            return updated!;
        }

        /// <summary>Deletes a title with its segments, chapters and tracks, if unchanged since <paramref name="rowVersion"/>.</summary>
        public async Task DeleteAsync(Guid titleId, int rowVersion, CancellationToken cancellationToken)
        {
            if (await ExecuteAsync("DELETE FROM title WHERE title_id = @TitleId AND row_version = @RowVersion", new { TitleId = titleId, RowVersion = rowVersion }, cancellationToken)
                .ConfigureAwait(false) == 0)
            {
                await ThrowConflictOrNotFoundAsync("title", "title_id", titleId, rowVersion, cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>Adds a segment to a title. An empty id lets the database generate it.</summary>
        public async Task<TitleSegment> AddSegmentAsync(TitleSegment segment, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertSegmentAsync(connection, null, segment, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists a title's segments in order.</summary>
        public Task<List<TitleSegment>> ListSegmentsAsync(Guid titleId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {SegmentColumns} FROM title_segment WHERE title_id = @TitleId ORDER BY sort_order",
                new { TitleId = titleId },
                MapSegment,
                cancellationToken);
        }

        /// <summary>Lists the segments of every title of a project.</summary>
        public Task<List<TitleSegment>> ListSegmentsForProjectAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {SegmentColumns} FROM title_segment WHERE title_id IN (SELECT title_id FROM title WHERE project_id = @ProjectId) "
                + "ORDER BY title_id, sort_order",
                new { ProjectId = projectId },
                MapSegment,
                cancellationToken);
        }

        /// <summary>Deletes a segment.</summary>
        public async Task DeleteSegmentAsync(Guid titleSegmentId, CancellationToken cancellationToken)
        {
            if (await ExecuteAsync("DELETE FROM title_segment WHERE title_segment_id = @Id", new { Id = titleSegmentId }, cancellationToken).ConfigureAwait(false) == 0)
            {
                throw new StudioRecordNotFoundException($"The title segment {titleSegmentId} does not exist.");
            }
        }

        internal static async Task<Title> InsertAsync(DbConnection connection, DbTransaction? transaction, Title title, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(title);
            Title? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO title (title_id, project_id, title_kind, production_number, display_name, release_year, sort_order, "
                + "encode_profile_id, priority_weight, end_action, is_in_play_all, notes) "
                + "VALUES (coalesce(@Id, gen_random_uuid()), @ProjectId, @TitleKind, @ProductionNumber, @DisplayName, @ReleaseYear, @SortOrder, "
                + $"@EncodeProfileId, @PriorityWeight, CAST(@EndActionJson AS jsonb), @IsInPlayAll, @Notes) RETURNING {Columns}",
                Parameters(title),
                Map,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static async Task<TitleSegment> InsertSegmentAsync(DbConnection connection, DbTransaction? transaction, TitleSegment segment, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(segment);
            TitleSegment? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO title_segment (title_segment_id, title_id, sort_order, segment_kind, asset_id, source_start_ms, source_end_ms, "
                + "duration_ms, settings) VALUES (coalesce(@Id, gen_random_uuid()), @TitleId, @SortOrder, @SegmentKind, @AssetId, @SourceStartMs, "
                + $"@SourceEndMs, @DurationMs, CAST(@SettingsJson AS jsonb)) RETURNING {SegmentColumns}",
                new
                {
                    Id = IdOrNull(segment.TitleSegmentId),
                    segment.TitleId,
                    segment.SortOrder,
                    SegmentKind = StudioEnumNames.ToName(segment.SegmentKind),
                    segment.AssetId,
                    SourceStartMs = segment.SourceStart?.TotalMilliseconds,
                    SourceEndMs = segment.SourceEnd?.TotalMilliseconds,
                    DurationMs = segment.Duration?.TotalMilliseconds,
                    segment.SettingsJson,
                },
                MapSegment,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static Title Map(StudioRow row)
        {
            return new Title
            {
                TitleId = row.Guid("title_id"),
                ProjectId = row.Guid("project_id"),
                TitleKind = row.Enum<TitleKind>("title_kind"),
                ProductionNumber = row.NullableString("production_number"),
                DisplayName = row.String("display_name"),
                ReleaseYear = row.NullableInt32("release_year"),
                SortOrder = row.Int32("sort_order"),
                EncodeProfileId = row.NullableGuid("encode_profile_id"),
                PriorityWeight = row.Decimal("priority_weight"),
                EndActionJson = row.String("end_action"),
                IsInPlayAll = row.Boolean("is_in_play_all"),
                Notes = row.NullableString("notes"),
                RowVersion = row.Int32("row_version"),
                Audit = row.Audit(),
            };
        }

        internal static TitleSegment MapSegment(StudioRow row)
        {
            return new TitleSegment
            {
                TitleSegmentId = row.Guid("title_segment_id"),
                TitleId = row.Guid("title_id"),
                SortOrder = row.Int32("sort_order"),
                SegmentKind = row.Enum<SegmentKind>("segment_kind"),
                AssetId = row.NullableGuid("asset_id"),
                SourceStart = row.NullableTimecode("source_start_ms"),
                SourceEnd = row.NullableTimecode("source_end_ms"),
                Duration = row.NullableTimecode("duration_ms"),
                SettingsJson = row.String("settings"),
                Audit = row.Audit(),
            };
        }

        private static object Parameters(Title title)
        {
            return new
            {
                Id = IdOrNull(title.TitleId),
                title.TitleId,
                title.ProjectId,
                TitleKind = StudioEnumNames.ToName(title.TitleKind),
                title.ProductionNumber,
                title.DisplayName,
                title.ReleaseYear,
                title.SortOrder,
                title.EncodeProfileId,
                title.PriorityWeight,
                title.EndActionJson,
                title.IsInPlayAll,
                title.Notes,
                title.RowVersion,
            };
        }
    }
}
