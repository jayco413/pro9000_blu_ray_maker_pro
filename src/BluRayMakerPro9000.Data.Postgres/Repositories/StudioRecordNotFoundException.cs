namespace BluRayMakerPro9000.Data.Postgres.Repositories
{
    /// <summary>
    /// A row the caller named does not exist.
    /// </summary>
    public sealed class StudioRecordNotFoundException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public StudioRecordNotFoundException(string message)
            : base(message)
        {
        }
    }
}
