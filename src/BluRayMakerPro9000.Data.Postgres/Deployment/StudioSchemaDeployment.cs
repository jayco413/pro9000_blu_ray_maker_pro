namespace BluRayMakerPro9000.Data.Postgres.Deployment
{
    /// <summary>
    /// What to deploy where. The connection string's login must be allowed to create the schema (or own it).
    /// </summary>
    public sealed record StudioSchemaDeployment
    {
        /// <summary>Gets the connection string (its own search path is replaced by <see cref="SchemaName"/>).</summary>
        public required string ConnectionString { get; init; }

        /// <summary>Gets the target schema; never <c>public</c>.</summary>
        public required string SchemaName { get; init; }

        /// <summary>Gets the folder holding the SQL partials.</summary>
        public string PartialsDirectory { get; init; } = StudioPartials.DefaultDirectory;

        /// <summary>Gets the role granted read/write access by partial 090, or <c>null</c> when the deployer is the only user.</summary>
        public string? EditorRole { get; init; }

        /// <summary>Gets whether to create the schema when it is missing.</summary>
        public bool CreateSchema { get; init; } = true;
    }
}
