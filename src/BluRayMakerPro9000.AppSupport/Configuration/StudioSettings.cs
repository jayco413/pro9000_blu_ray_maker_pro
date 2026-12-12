namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// Every setting the studio executables use, bound from <c>appsettings.json</c>, the environment's
    /// <c>appsettings.&lt;Environment&gt;.json</c>, the optional override folder and <c>BDMAKER_</c> environment variables
    /// (see <see cref="StudioConfigurationLoader"/>).
    /// </summary>
    public sealed record StudioSettings
    {
        /// <summary>Gets the environment name (from <c>DOTNET_ENVIRONMENT</c>).</summary>
        public required string EnvironmentName { get; init; }

        /// <summary>Gets the database settings.</summary>
        public required StudioDatabaseOptions Database { get; init; }

        /// <summary>Gets the workspaces.</summary>
        public required WorkspaceOptions Workspace { get; init; }

        /// <summary>Gets the read-only media roots.</summary>
        public required MediaRootsOptions MediaRoots { get; init; }

        /// <summary>Gets the tool locations.</summary>
        public required ToolOptions Tools { get; init; }

        /// <summary>
        /// Gets the override folder that was searched (<c>BDMAKER_CONFIG_DIR</c> or the per-user configuration folder),
        /// or <c>null</c> when none applies.
        /// </summary>
        public string? OverrideDirectory { get; init; }

        /// <summary>Gets the override files that were loaded from <see cref="OverrideDirectory"/>, in load order.</summary>
        public IReadOnlyList<string> OverrideFiles { get; init; } = [];
    }
}
