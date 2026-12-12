namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// The environment or configuration is missing something the executables need (exit code "environment missing").
    /// Messages name the setting to fix and never contain a secret.
    /// </summary>
    public sealed class StudioConfigurationException : Exception
    {
        /// <summary>Creates the exception.</summary>
        public StudioConfigurationException(string message)
            : base(message)
        {
        }
    }
}
