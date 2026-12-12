using System.Data;
using System.Data.Common;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using BluRayMakerPro9000.Domain.Models;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// Loads a whole project (every authoring table; build records excluded) in one repeatable-read transaction, so
    /// the snapshot is consistent even while others edit.
    /// </summary>
    public sealed class ProjectSnapshotReader : StudioRepositoryBase
    {
        /// <summary>Creates the reader.</summary>
        public ProjectSnapshotReader(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Loads the project with slug <paramref name="slug"/>, or returns <c>null</c> when there is none.</summary>
        public async Task<ProjectSnapshot?> LoadAsync(string slug, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using DbTransaction transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken).ConfigureAwait(false);
            Project? project = await QuerySingleOrDefaultAsync(
                connection, transaction, $"SELECT {ProjectRepository.Columns} FROM project WHERE slug = @Slug", new { Slug = slug }, ProjectRepository.Map, cancellationToken)
                .ConfigureAwait(false);
            if (project is null)
            {
                return null;
            }

            var p = new { project.ProjectId };
            const string Titles = "SELECT title_id FROM title WHERE project_id = @ProjectId";
            const string Menus = "SELECT menu_id FROM menu WHERE project_id = @ProjectId";
            const string Pages = "SELECT menu_page_id FROM menu_page WHERE menu_id IN (" + Menus + ")";
            ProjectSnapshot snapshot = new()
            {
                Project = project,
                Assets = await QueryAsync(connection, transaction, $"SELECT {AssetRepository.Columns} FROM asset WHERE project_id = @ProjectId", p, AssetRepository.Map, cancellationToken).ConfigureAwait(false),
                EncodeProfiles = await QueryAsync(connection, transaction, $"SELECT {EncodeProfileRepository.Columns} FROM encode_profile WHERE project_id = @ProjectId", p, EncodeProfileRepository.Map, cancellationToken).ConfigureAwait(false),
                Titles = await QueryAsync(connection, transaction, $"SELECT {TitleRepository.Columns} FROM title WHERE project_id = @ProjectId", p, TitleRepository.Map, cancellationToken).ConfigureAwait(false),
                Segments = await QueryAsync(connection, transaction, $"SELECT {TitleRepository.SegmentColumns} FROM title_segment WHERE title_id IN ({Titles})", p, TitleRepository.MapSegment, cancellationToken).ConfigureAwait(false),
                Chapters = await QueryAsync(connection, transaction, $"SELECT {ChapterRepository.Columns} FROM chapter WHERE title_id IN ({Titles})", p, ChapterRepository.Map, cancellationToken).ConfigureAwait(false),
                AudioTracks = await QueryAsync(connection, transaction, $"SELECT {AudioTrackRepository.Columns} FROM audio_track WHERE title_id IN ({Titles})", p, AudioTrackRepository.Map, cancellationToken).ConfigureAwait(false),
                SubtitleTracks = await QueryAsync(connection, transaction, $"SELECT {SubtitleTrackRepository.Columns} FROM subtitle_track WHERE title_id IN ({Titles})", p, SubtitleTrackRepository.Map, cancellationToken).ConfigureAwait(false),
                Menus = await QueryAsync(connection, transaction, $"SELECT {MenuRepository.Columns} FROM menu WHERE project_id = @ProjectId", p, MenuRepository.MapMenu, cancellationToken).ConfigureAwait(false),
                MenuPages = await QueryAsync(connection, transaction, $"SELECT {MenuRepository.PageColumns} FROM menu_page WHERE menu_id IN ({Menus})", p, MenuRepository.MapPage, cancellationToken).ConfigureAwait(false),
                MenuElements = await QueryAsync(connection, transaction, $"SELECT {MenuRepository.ElementColumns} FROM menu_element WHERE menu_page_id IN ({Pages})", p, MenuRepository.MapElement, cancellationToken).ConfigureAwait(false),
            };
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return snapshot;
        }
    }
}
