using System.Data.Common;
using BluRayMakerPro9000.Domain.Models;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Stores subtitle tracks (table <c>subtitle_track</c>).
    /// </summary>
    public sealed class SubtitleTrackRepository : StudioRepositoryBase
    {
        internal const string Columns =
            "subtitle_track_id, title_id, sort_order, language_code, track_label, asset_id, is_default, is_forced, is_hearing_impaired, "
            + "settings::text AS settings, created_by, created_date, modified_by, modified_date";

        /// <summary>Creates the repository.</summary>
        public SubtitleTrackRepository(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Adds a track. An empty id lets the database generate it.</summary>
        public async Task<SubtitleTrack> AddAsync(SubtitleTrack track, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertAsync(connection, null, track, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists a title's subtitle tracks in stream order.</summary>
        public Task<List<SubtitleTrack>> ListAsync(Guid titleId, CancellationToken cancellationToken)
        {
            return QueryAsync($"SELECT {Columns} FROM subtitle_track WHERE title_id = @TitleId ORDER BY sort_order", new { TitleId = titleId }, Map, cancellationToken);
        }

        /// <summary>Lists the subtitle tracks of every title of a project.</summary>
        public Task<List<SubtitleTrack>> ListForProjectAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {Columns} FROM subtitle_track WHERE title_id IN (SELECT title_id FROM title WHERE project_id = @ProjectId) ORDER BY title_id, sort_order",
                new { ProjectId = projectId },
                Map,
                cancellationToken);
        }

        /// <summary>Deletes a track.</summary>
        public async Task DeleteAsync(Guid subtitleTrackId, CancellationToken cancellationToken)
        {
            if (await ExecuteAsync("DELETE FROM subtitle_track WHERE subtitle_track_id = @Id", new { Id = subtitleTrackId }, cancellationToken).ConfigureAwait(false) == 0)
            {
                throw new StudioRecordNotFoundException($"The subtitle track {subtitleTrackId} does not exist.");
            }
        }

        internal static async Task<SubtitleTrack> InsertAsync(DbConnection connection, DbTransaction? transaction, SubtitleTrack track, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(track);
            SubtitleTrack? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO subtitle_track (subtitle_track_id, title_id, sort_order, language_code, track_label, asset_id, is_default, is_forced, "
                + "is_hearing_impaired, settings) VALUES (coalesce(@Id, gen_random_uuid()), @TitleId, @SortOrder, @LanguageCode, @TrackLabel, @AssetId, "
                + $"@IsDefault, @IsForced, @IsHearingImpaired, CAST(@SettingsJson AS jsonb)) RETURNING {Columns}",
                new
                {
                    Id = IdOrNull(track.SubtitleTrackId),
                    track.TitleId,
                    track.SortOrder,
                    LanguageCode = track.Language.Value,
                    track.TrackLabel,
                    track.AssetId,
                    track.IsDefault,
                    track.IsForced,
                    track.IsHearingImpaired,
                    track.SettingsJson,
                },
                Map,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static SubtitleTrack Map(StudioRow row)
        {
            return new SubtitleTrack
            {
                SubtitleTrackId = row.Guid("subtitle_track_id"),
                TitleId = row.Guid("title_id"),
                SortOrder = row.Int32("sort_order"),
                Language = row.Language("language_code"),
                TrackLabel = row.String("track_label"),
                AssetId = row.Guid("asset_id"),
                IsDefault = row.Boolean("is_default"),
                IsForced = row.Boolean("is_forced"),
                IsHearingImpaired = row.Boolean("is_hearing_impaired"),
                SettingsJson = row.String("settings"),
                Audit = row.Audit(),
            };
        }
    }
}
