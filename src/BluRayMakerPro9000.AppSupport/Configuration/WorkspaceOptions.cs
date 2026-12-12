namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// Writable workspaces (configuration section <c>Workspace</c>; MEDIA_AND_SOURCE_GUIDELINES.md section 2).
    /// </summary>
    public sealed class WorkspaceOptions
    {
        /// <summary>The configuration section name.</summary>
        public const string SectionName = "Workspace";

        /// <summary>Gets or sets the heavy media workspace (encodes, streams, BDMV and ISO staging).</summary>
        public string MediaRoot { get; set; } = string.Empty;

        /// <summary>Gets or sets the operational workspace (logs, temp, builds).</summary>
        public string OperationalRoot { get; set; } = string.Empty;
    }
}
