namespace BluRayMakerPro9000.Data.Postgres.Export
{
    /// <summary>
    /// An import was refused, for example because the target project already has content.
    /// </summary>
    public sealed class ProjectImportException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public ProjectImportException(string message)
            : base(message)
        {
        }
    }
}
