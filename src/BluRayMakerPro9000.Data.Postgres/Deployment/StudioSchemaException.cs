namespace BluRayMakerPro9000.Data.Postgres.Deployment
{
    /// <summary>
    /// The studio schema is missing, out of date or inconsistent with the partials this build ships.
    /// </summary>
    public sealed class StudioSchemaException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public StudioSchemaException(string message)
            : base(message)
        {
        }

        /// <summary>Creates the exception with a cause.</summary>
        public StudioSchemaException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
