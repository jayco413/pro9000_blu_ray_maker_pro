namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// How to import a project snapshot.
    /// </summary>
    public sealed record ProjectImportOptions
    {
        /// <summary>Gets the slug to import as, or <c>null</c> to keep the snapshot's slug.</summary>
        public string? TargetSlug { get; init; }

        /// <summary>
        /// Gets whether every row gets a new id (copying a project or a template beside the original). When false the
        /// snapshot's ids are kept (recovery into a database that does not hold them).
        /// </summary>
        public bool AssignNewIds { get; init; }
    }
}
