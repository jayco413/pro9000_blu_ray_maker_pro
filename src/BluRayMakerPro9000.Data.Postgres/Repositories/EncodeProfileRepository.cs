using System.Data.Common;
using BluRayMakerPro9000.Domain.Models;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Stores encode profiles (table <c>encode_profile</c>).
    /// </summary>
    public sealed class EncodeProfileRepository : StudioRepositoryBase
    {
        internal const string Columns =
            "encode_profile_id, project_id, profile_name, video_settings::text AS video_settings, audio_settings::text AS audio_settings, "
            + "row_version, created_by, created_date, modified_by, modified_date";

        /// <summary>Creates the repository.</summary>
        public EncodeProfileRepository(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Adds a profile. An empty id lets the database generate it.</summary>
        public async Task<EncodeProfile> AddAsync(EncodeProfile profile, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertAsync(connection, null, profile, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists a project's profiles by name.</summary>
        public Task<List<EncodeProfile>> ListAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {Columns} FROM encode_profile WHERE project_id = @ProjectId ORDER BY profile_name",
                new { ProjectId = projectId },
                Map,
                cancellationToken);
        }

        /// <summary>Saves a changed profile if unchanged since its <see cref="EncodeProfile.RowVersion"/>.</summary>
        /// <exception cref="ConcurrencyConflictException">Someone else changed it.</exception>
        public async Task<EncodeProfile> UpdateAsync(EncodeProfile profile, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(profile);
            EncodeProfile? updated = await QuerySingleOrDefaultAsync(
                "UPDATE encode_profile SET profile_name = @ProfileName, video_settings = CAST(@VideoSettingsJson AS jsonb), "
                + "audio_settings = CAST(@AudioSettingsJson AS jsonb) "
                + $"WHERE encode_profile_id = @EncodeProfileId AND row_version = @RowVersion RETURNING {Columns}",
                new { profile.ProfileName, profile.VideoSettingsJson, profile.AudioSettingsJson, profile.EncodeProfileId, profile.RowVersion },
                Map,
                cancellationToken).ConfigureAwait(false);
            if (updated is null)
            {
                await ThrowConflictOrNotFoundAsync("encode_profile", "encode_profile_id", profile.EncodeProfileId, profile.RowVersion, cancellationToken)
                    .ConfigureAwait(false);
            }

            return updated!;
        }

        internal static async Task<EncodeProfile> InsertAsync(DbConnection connection, DbTransaction? transaction, EncodeProfile profile, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(profile);
            EncodeProfile? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO encode_profile (encode_profile_id, project_id, profile_name, video_settings, audio_settings) "
                + "VALUES (coalesce(@Id, gen_random_uuid()), @ProjectId, @ProfileName, CAST(@VideoSettingsJson AS jsonb), CAST(@AudioSettingsJson AS jsonb)) "
                + $"RETURNING {Columns}",
                new { Id = IdOrNull(profile.EncodeProfileId), profile.ProjectId, profile.ProfileName, profile.VideoSettingsJson, profile.AudioSettingsJson },
                Map,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static EncodeProfile Map(StudioRow row)
        {
            return new EncodeProfile
            {
                EncodeProfileId = row.Guid("encode_profile_id"),
                ProjectId = row.Guid("project_id"),
                ProfileName = row.String("profile_name"),
                VideoSettingsJson = row.String("video_settings"),
                AudioSettingsJson = row.String("audio_settings"),
                RowVersion = row.Int32("row_version"),
                Audit = row.Audit(),
            };
        }
    }
}
