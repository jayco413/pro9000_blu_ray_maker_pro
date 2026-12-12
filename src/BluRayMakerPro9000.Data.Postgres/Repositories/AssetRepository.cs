using System.Data.Common;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Stores asset references and inline design assets (table <c>asset</c>). Updates and deletes are guarded by
    /// <c>row_version</c>.
    /// </summary>
    public sealed class AssetRepository : StudioRepositoryBase
    {
        internal const string Columns =
            "asset_id, project_id, asset_kind, display_name, source_path, is_read_only_source, size_bytes, last_write_date_time, "
            + "quick_hash, full_sha256, probe::text AS probe, probe_date_time, content, content_type, rights_status, rights_note, notes, "
            + "row_version, created_by, created_date, modified_by, modified_date";

        /// <summary>Creates the repository.</summary>
        public AssetRepository(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Adds an asset. An empty id lets the database generate it.</summary>
        public async Task<Asset> AddAsync(Asset asset, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertAsync(connection, null, asset, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Finds an asset by id.</summary>
        public Task<Asset?> GetAsync(Guid assetId, CancellationToken cancellationToken)
        {
            return QuerySingleOrDefaultAsync($"SELECT {Columns} FROM asset WHERE asset_id = @AssetId", new { AssetId = assetId }, Map, cancellationToken);
        }

        /// <summary>Lists a project's assets by display name.</summary>
        public Task<List<Asset>> ListAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {Columns} FROM asset WHERE project_id = @ProjectId ORDER BY display_name, asset_id",
                new { ProjectId = projectId },
                Map,
                cancellationToken);
        }

        /// <summary>Saves a changed asset if unchanged since its <see cref="Asset.RowVersion"/>.</summary>
        /// <exception cref="ConcurrencyConflictException">Someone else changed it.</exception>
        public async Task<Asset> UpdateAsync(Asset asset, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(asset);
            Asset? updated = await QuerySingleOrDefaultAsync(
                "UPDATE asset SET asset_kind = @AssetKind, display_name = @DisplayName, source_path = @SourcePath, "
                + "is_read_only_source = @IsReadOnlySource, size_bytes = @SizeBytes, last_write_date_time = @LastWriteDateTime, "
                + "quick_hash = @QuickHash, full_sha256 = @FullSha256, probe = CAST(@ProbeJson AS jsonb), probe_date_time = @ProbeDateTime, "
                + "content = @Content, content_type = @ContentType, rights_status = @RightsStatus, rights_note = @RightsNote, notes = @Notes "
                + $"WHERE asset_id = @AssetId AND row_version = @RowVersion RETURNING {Columns}",
                Parameters(asset),
                Map,
                cancellationToken).ConfigureAwait(false);
            if (updated is null)
            {
                await ThrowConflictOrNotFoundAsync("asset", "asset_id", asset.AssetId, asset.RowVersion, cancellationToken).ConfigureAwait(false);
            }

            return updated!;
        }

        /// <summary>Deletes an asset if unchanged since <paramref name="rowVersion"/>.</summary>
        public async Task DeleteAsync(Guid assetId, int rowVersion, CancellationToken cancellationToken)
        {
            if (await ExecuteAsync("DELETE FROM asset WHERE asset_id = @AssetId AND row_version = @RowVersion", new { AssetId = assetId, RowVersion = rowVersion }, cancellationToken)
                .ConfigureAwait(false) == 0)
            {
                await ThrowConflictOrNotFoundAsync("asset", "asset_id", assetId, rowVersion, cancellationToken).ConfigureAwait(false);
            }
        }

        internal static async Task<Asset> InsertAsync(DbConnection connection, DbTransaction? transaction, Asset asset, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(asset);
            Asset? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO asset (asset_id, project_id, asset_kind, display_name, source_path, is_read_only_source, size_bytes, "
                + "last_write_date_time, quick_hash, full_sha256, probe, probe_date_time, content, content_type, rights_status, rights_note, notes) "
                + "VALUES (coalesce(@Id, gen_random_uuid()), @ProjectId, @AssetKind, @DisplayName, @SourcePath, @IsReadOnlySource, @SizeBytes, "
                + "@LastWriteDateTime, @QuickHash, @FullSha256, CAST(@ProbeJson AS jsonb), @ProbeDateTime, @Content, @ContentType, @RightsStatus, "
                + $"@RightsNote, @Notes) RETURNING {Columns}",
                Parameters(asset),
                Map,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static Asset Map(StudioRow row)
        {
            return new Asset
            {
                AssetId = row.Guid("asset_id"),
                ProjectId = row.Guid("project_id"),
                AssetKind = row.Enum<AssetKind>("asset_kind"),
                DisplayName = row.String("display_name"),
                SourcePath = row.NullableString("source_path"),
                IsReadOnlySource = row.Boolean("is_read_only_source"),
                SizeBytes = row.NullableInt64("size_bytes"),
                LastWriteDateTime = row.NullableDateTimeOffset("last_write_date_time"),
                QuickHash = row.NullableString("quick_hash"),
                FullSha256 = row.NullableString("full_sha256"),
                ProbeJson = row.NullableString("probe"),
                ProbeDateTime = row.NullableDateTimeOffset("probe_date_time"),
                Content = row.NullableBytes("content"),
                ContentType = row.NullableString("content_type"),
                RightsStatus = row.Enum<RightsStatus>("rights_status"),
                RightsNote = row.NullableString("rights_note"),
                Notes = row.NullableString("notes"),
                RowVersion = row.Int32("row_version"),
                Audit = row.Audit(),
            };
        }

        private static object Parameters(Asset asset)
        {
            return new
            {
                Id = IdOrNull(asset.AssetId),
                asset.AssetId,
                asset.ProjectId,
                AssetKind = StudioEnumNames.ToName(asset.AssetKind),
                asset.DisplayName,
                asset.SourcePath,
                asset.IsReadOnlySource,
                asset.SizeBytes,
                LastWriteDateTime = Utc(asset.LastWriteDateTime),
                asset.QuickHash,
                asset.FullSha256,
                asset.ProbeJson,
                ProbeDateTime = Utc(asset.ProbeDateTime),
                asset.Content,
                asset.ContentType,
                RightsStatus = StudioEnumNames.ToName(asset.RightsStatus),
                asset.RightsNote,
                asset.Notes,
                asset.RowVersion,
            };
        }
    }
}
