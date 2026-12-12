namespace BluRayMakerPro9000.Data.Postgres.Deployment
{
    /// <summary>
    /// What a deployment did.
    /// </summary>
    public sealed record StudioSchemaDeploymentResult
    {
        /// <summary>Gets the schema deployed to.</summary>
        public required string SchemaName { get; init; }

        /// <summary>Gets whether the schema was created by this deployment.</summary>
        public required bool CreatedSchema { get; init; }

        /// <summary>Gets the partials applied by this deployment, in order.</summary>
        public required IReadOnlyList<string> AppliedPartials { get; init; }

        /// <summary>Gets the partials that were already applied.</summary>
        public required IReadOnlyList<string> SkippedPartials { get; init; }
    }
}
