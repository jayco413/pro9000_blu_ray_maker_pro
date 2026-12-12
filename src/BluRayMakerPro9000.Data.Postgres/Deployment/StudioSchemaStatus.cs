namespace BluRayMakerPro9000.Data.Postgres.Deployment
{
    /// <summary>
    /// The state of a studio schema compared with the partials this build ships.
    /// </summary>
    public sealed record StudioSchemaStatus
    {
        /// <summary>Gets where the status was read (no credentials).</summary>
        public required string Target { get; init; }

        /// <summary>Gets the server version string.</summary>
        public required string ServerVersion { get; init; }

        /// <summary>Gets the login (<c>current_user</c>).</summary>
        public required string CurrentUser { get; init; }

        /// <summary>Gets whether the connection uses TLS.</summary>
        public required bool IsTls { get; init; }

        /// <summary>Gets the schema name.</summary>
        public required string SchemaName { get; init; }

        /// <summary>Gets whether the schema exists.</summary>
        public required bool SchemaExists { get; init; }

        /// <summary>Gets the partials recorded as applied, in name order.</summary>
        public required IReadOnlyList<string> AppliedPartials { get; init; }

        /// <summary>Gets the shipped partials not yet applied, in application order.</summary>
        public required IReadOnlyList<string> PendingPartials { get; init; }

        /// <summary>Gets applied partials whose shipped text differs from what was applied.</summary>
        public required IReadOnlyList<string> EditedPartials { get; init; }

        /// <summary>Gets the tables in the schema, in name order.</summary>
        public required IReadOnlyList<string> Tables { get; init; }

        /// <summary>Gets the number of projects, or <c>null</c> when the project table does not exist.</summary>
        public long? ProjectCount { get; init; }

        /// <summary>Gets whether the schema is deployed and matches this build.</summary>
        public bool IsCurrent => SchemaExists && PendingPartials.Count == 0 && EditedPartials.Count == 0;
    }
}
