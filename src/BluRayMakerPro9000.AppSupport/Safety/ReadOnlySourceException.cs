namespace BluRayMakerPro9000.AppSupport.Safety
{
    /// <summary>
    /// A write was about to go under a read-only archival root; nothing was written.
    /// </summary>
    public sealed class ReadOnlySourceException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public ReadOnlySourceException(string message)
            : base(message)
        {
        }
    }
}
