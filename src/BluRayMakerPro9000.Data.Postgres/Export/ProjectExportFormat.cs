namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// Identity of the project export format.
    /// </summary>
    public static class ProjectExportFormat
    {
        /// <summary>The <c>format</c> member of every export.</summary>
        public const string FormatName = "bluray-studio-project";

        /// <summary>The schema version written by this build (readers accept this version only).</summary>
        public const int SchemaVersion = 1;

        /// <summary>The <c>sourceOfTruth</c> member: the export is a copy, the database is the original.</summary>
        public const string SourceOfTruth = "database";
    }
}
