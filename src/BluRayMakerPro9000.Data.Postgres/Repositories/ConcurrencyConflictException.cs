namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// An update or delete expected a row version that is no longer current: someone else changed the row first.
    /// Reload the row and apply the change again.
    /// </summary>
    public sealed class ConcurrencyConflictException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="entity">The kind of row, for example <c>project</c>.</param>
        /// <param name="id">The row id.</param>
        /// <param name="expectedRowVersion">The version the caller held.</param>
        public ConcurrencyConflictException(string entity, Guid id, int expectedRowVersion)
            : base($"The {entity} {id} was changed by someone else (you had version {expectedRowVersion}). Reload it and try again.")
        {
            Entity = entity;
            Id = id;
            ExpectedRowVersion = expectedRowVersion;
        }

        /// <summary>Gets the kind of row.</summary>
        public string Entity { get; }

        /// <summary>Gets the row id.</summary>
        public Guid Id { get; }

        /// <summary>Gets the version the caller held.</summary>
        public int ExpectedRowVersion { get; }
    }
}
