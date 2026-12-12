namespace BluRayMakerPro9000.AppSupport.Services
{
    /// <summary>
    /// Where an export was written and what it contains.
    /// </summary>
    /// <param name="Slug">The project exported.</param>
    /// <param name="Path">The export file.</param>
    /// <param name="ProvenancePath">The provenance sidecar.</param>
    /// <param name="Sha256">The SHA-256 of the export file's bytes.</param>
    /// <param name="Changed">Whether the file content changed (false when the export was already current).</param>
    public sealed record ProjectExportResult(string Slug, string Path, string ProvenancePath, string Sha256, bool Changed);
}
