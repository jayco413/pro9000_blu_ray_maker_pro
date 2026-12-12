namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// A project export file is not in the expected format, or names a schema version this build does not read.
    /// </summary>
    public sealed class ProjectExportFormatException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public ProjectExportFormatException(string message)
            : base(message)
        {
        }

        /// <summary>Creates the exception with a cause.</summary>
        public ProjectExportFormatException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
