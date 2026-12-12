namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// What an import stored.
    /// </summary>
    public sealed record ProjectImportResult
    {
        /// <summary>Gets the project id.</summary>
        public required Guid ProjectId { get; init; }

        /// <summary>Gets the project slug.</summary>
        public required string Slug { get; init; }

        /// <summary>Gets whether the import created the project (false when it filled an existing empty project).</summary>
        public required bool CreatedProject { get; init; }

        /// <summary>Gets the number of rows stored per table.</summary>
        public required IReadOnlyDictionary<string, int> RowCounts { get; init; }
    }
}
