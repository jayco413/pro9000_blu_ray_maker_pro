using System.Data.Common;
using Dapper;
using BluRayMakerPro9000.Domain.Models;
using JayCo413.DataManager.GeneralDatabase;

namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// Stores chapter marks (table <c>chapter</c>).
    /// </summary>
    public sealed class ChapterRepository : StudioRepositoryBase
    {
        internal const string Columns =
            "chapter_id, title_id, chapter_number, chapter_name, start_ms, thumbnail_ms, created_by, created_date, modified_by, modified_date";

        /// <summary>Creates the repository.</summary>
        public ChapterRepository(DbConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        /// <summary>Adds a chapter. An empty id lets the database generate it.</summary>
        public async Task<Chapter> AddAsync(Chapter chapter, CancellationToken cancellationToken)
        {
            await using DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            return await InsertAsync(connection, null, chapter, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Lists a title's chapters by number.</summary>
        public Task<List<Chapter>> ListAsync(Guid titleId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {Columns} FROM chapter WHERE title_id = @TitleId ORDER BY chapter_number",
                new { TitleId = titleId },
                Map,
                cancellationToken);
        }

        /// <summary>Lists the chapters of every title of a project.</summary>
        public Task<List<Chapter>> ListForProjectAsync(Guid projectId, CancellationToken cancellationToken)
        {
            return QueryAsync(
                $"SELECT {Columns} FROM chapter WHERE title_id IN (SELECT title_id FROM title WHERE project_id = @ProjectId) "
                + "ORDER BY title_id, chapter_number",
                new { ProjectId = projectId },
                Map,
                cancellationToken);
        }

        /// <summary>Saves a changed chapter (name, number, times).</summary>
        public async Task<Chapter> UpdateAsync(Chapter chapter, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(chapter);
            return await QuerySingleOrDefaultAsync(
                "UPDATE chapter SET chapter_number = @ChapterNumber, chapter_name = @ChapterName, start_ms = @StartMs, thumbnail_ms = @ThumbnailMs "
                + $"WHERE chapter_id = @ChapterId RETURNING {Columns}",
                Parameters(chapter),
                Map,
                cancellationToken).ConfigureAwait(false)
                ?? throw new StudioRecordNotFoundException($"The chapter {chapter.ChapterId} does not exist.");
        }

        /// <summary>Deletes a chapter.</summary>
        public async Task DeleteAsync(Guid chapterId, CancellationToken cancellationToken)
        {
            if (await ExecuteAsync("DELETE FROM chapter WHERE chapter_id = @Id", new { Id = chapterId }, cancellationToken).ConfigureAwait(false) == 0)
            {
                throw new StudioRecordNotFoundException($"The chapter {chapterId} does not exist.");
            }
        }

        /// <summary>
        /// Deletes a chapter and, in the same transaction, renumbers the title's later chapters down by one so the numbering
        /// stays 1..n without a gap.
        /// </summary>
        /// <exception cref="StudioRecordNotFoundException">The chapter does not exist.</exception>
        public async Task DeleteAndCloseGapAsync(Guid chapterId, CancellationToken cancellationToken)
        {
            bool found;
            await using (DbConnection connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            await using (DbTransaction transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false))
            {
                List<(Guid TitleId, int Number)> deleted = [.. await connection.QueryAsync<(Guid TitleId, int Number)>(new CommandDefinition(
                    "DELETE FROM chapter WHERE chapter_id = @Id RETURNING title_id AS TitleId, chapter_number AS Number",
                    new { Id = chapterId },
                    transaction,
                    cancellationToken: cancellationToken)).ConfigureAwait(false)];
                found = deleted.Count > 0;
                if (found)
                {
                    // One at a time, lowest first: the unique (title, number) key is checked per row.
                    List<(Guid Id, int Number)> later = [.. await connection.QueryAsync<(Guid Id, int Number)>(new CommandDefinition(
                        "SELECT chapter_id AS Id, chapter_number AS Number FROM chapter WHERE title_id = @TitleId AND chapter_number > @Number ORDER BY chapter_number",
                        new { deleted[0].TitleId, deleted[0].Number },
                        transaction,
                        cancellationToken: cancellationToken)).ConfigureAwait(false)];
                    foreach ((Guid id, int number) in later)
                    {
                        await connection.ExecuteAsync(new CommandDefinition(
                            "UPDATE chapter SET chapter_number = @Number WHERE chapter_id = @Id",
                            new { Id = id, Number = number - 1 },
                            transaction,
                            cancellationToken: cancellationToken)).ConfigureAwait(false);
                    }

                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                }
            }

            if (!found)
            {
                throw new StudioRecordNotFoundException($"The chapter {chapterId} does not exist.");
            }
        }

        internal static async Task<Chapter> InsertAsync(DbConnection connection, DbTransaction? transaction, Chapter chapter, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(chapter);
            Chapter? inserted = await QuerySingleOrDefaultAsync(
                connection,
                transaction,
                "INSERT INTO chapter (chapter_id, title_id, chapter_number, chapter_name, start_ms, thumbnail_ms) "
                + $"VALUES (coalesce(@Id, gen_random_uuid()), @TitleId, @ChapterNumber, @ChapterName, @StartMs, @ThumbnailMs) RETURNING {Columns}",
                Parameters(chapter),
                Map,
                cancellationToken).ConfigureAwait(false);
            return inserted!;
        }

        internal static Chapter Map(StudioRow row)
        {
            return new Chapter
            {
                ChapterId = row.Guid("chapter_id"),
                TitleId = row.Guid("title_id"),
                ChapterNumber = row.Int32("chapter_number"),
                ChapterName = row.String("chapter_name"),
                Start = row.Timecode("start_ms"),
                Thumbnail = row.NullableTimecode("thumbnail_ms"),
                Audit = row.Audit(),
            };
        }

        private static object Parameters(Chapter chapter)
        {
            return new
            {
                Id = IdOrNull(chapter.ChapterId),
                chapter.ChapterId,
                chapter.TitleId,
                chapter.ChapterNumber,
                chapter.ChapterName,
                StartMs = chapter.Start.TotalMilliseconds,
                ThumbnailMs = chapter.Thumbnail?.TotalMilliseconds,
            };
        }
    }
}
