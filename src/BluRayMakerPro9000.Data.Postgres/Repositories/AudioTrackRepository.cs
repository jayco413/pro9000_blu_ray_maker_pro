using System.Data.Common;
using BluRayMakerPro9000.Domain.Models;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Stores audio tracks (table <c>audio_track</c>).
    /// </summary>
    public sealed class AudioTrackRepository : StudioRepositoryBase
    {
        internal const string Columns =
            "audio_track_id, title_id, sort_order, language_code, track_label, asset_id, offset_ms, is_commentary, is_default, "
            + "settings::text AS settings, created_by, created_date, modified_by, modified_date";

        /// <summary>Creates the repository.</summary>
        public AudioTrackRepository(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Adds a track. An empty id lets the database generate it.</summary>
        public async Task<AudioTrack> AddAsync(AudioTrack track, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertAsync(connection, null, track, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists a title's audio tracks in stream order.</summary>
        public Task<List<AudioTrack>> ListAsync(Guid titleId, CancellationToken cancellationToken)
        {
            return QueryAsync($"SELECT {Columns} FROM audio_track WHERE title_id = @TitleId ORDER BY sort_order", new { TitleId = titleId }, Map, cancellationToken);
        }

        /// <summary>Lists the audio tracks of every title of a project.</summary>
        public Task<List<AudioTrack>> ListForProjectAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {Columns} FROM audio_track WHERE title_id IN (SELECT title_id FROM title WHERE project_id = @ProjectId) ORDER BY title_id, sort_order",
                new { ProjectId = projectId },
                Map,
                cancellationToken);
        }

        /// <summary>Deletes a track.</summary>
        public async Task DeleteAsync(Guid audioTrackId, CancellationToken cancellationToken)
        {
            if (await ExecuteAsync("DELETE FROM audio_track WHERE audio_track_id = @Id", new { Id = audioTrackId }, cancellationToken).ConfigureAwait(false) == 0)
            {
                throw new StudioRecordNotFoundException($"The audio track {audioTrackId} does not exist.");
            }
        }

        internal static async Task<AudioTrack> InsertAsync(DbConnection connection, DbTransaction? transaction, AudioTrack track, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(track);
            AudioTrack? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO audio_track (audio_track_id, title_id, sort_order, language_code, track_label, asset_id, offset_ms, is_commentary, "
                + "is_default, settings) VALUES (coalesce(@Id, gen_random_uuid()), @TitleId, @SortOrder, @LanguageCode, @TrackLabel, @AssetId, "
                + $"@OffsetMilliseconds, @IsCommentary, @IsDefault, CAST(@SettingsJson AS jsonb)) RETURNING {Columns}",
                new
                {
                    Id = IdOrNull(track.AudioTrackId),
                    track.TitleId,
                    track.SortOrder,
                    LanguageCode = track.Language.Value,
                    track.TrackLabel,
                    track.AssetId,
                    track.OffsetMilliseconds,
                    track.IsCommentary,
                    track.IsDefault,
                    track.SettingsJson,
                },
                Map,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static AudioTrack Map(StudioRow row)
        {
            return new AudioTrack
            {
                AudioTrackId = row.Guid("audio_track_id"),
                TitleId = row.Guid("title_id"),
                SortOrder = row.Int32("sort_order"),
                Language = row.Language("language_code"),
                TrackLabel = row.String("track_label"),
                AssetId = row.NullableGuid("asset_id"),
                OffsetMilliseconds = row.Int64("offset_ms"),
                IsCommentary = row.Boolean("is_commentary"),
                IsDefault = row.Boolean("is_default"),
                SettingsJson = row.String("settings"),
                Audit = row.Audit(),
            };
        }
    }
}
