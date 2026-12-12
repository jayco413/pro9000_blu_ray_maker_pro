namespace BluRayMakerPro9000.AppSupport.Environment
{
    /// <summary>
    /// Reads the real process environment.
    /// </summary>
    public sealed class SystemEnvironmentReader : IEnvironmentReader
    {
        /// <inheritdoc />
        public string UserName => System.Environment.UserName;

        /// <inheritdoc />
        public string MachineName => System.Environment.MachineName;

        /// <inheritdoc />
        public string? GetVariable(string name)
        {
            return System.Environment.GetEnvironmentVariable(name);
        }

        /// <inheritdoc />
        public string ExpandVariables(string text)
        {
            return System.Environment.ExpandEnvironmentVariables(text);
        }
    }
}
