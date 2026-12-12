namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// Archival source locations that must never be written (configuration section <c>MediaRoots</c>).
    /// </summary>
    public sealed class MediaRootsOptions
    {
        /// <summary>The configuration section name.</summary>
        public const string SectionName = "MediaRoots";

        /// <summary>Gets or sets the read-only roots.</summary>
        public List<string> ReadOnly { get; set; } = [];
    }
}
