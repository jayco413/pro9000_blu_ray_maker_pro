namespace BluRayMakerPro9000.AppSupport.Services
{
    /// <summary>
    /// A request the project data cannot satisfy (unknown project or title, duplicate slug, missing file). The message
    /// says what to do.
    /// </summary>
    public sealed class StudioCommandException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public StudioCommandException(string message)
            : base(message)
        {
        }
    }
}
