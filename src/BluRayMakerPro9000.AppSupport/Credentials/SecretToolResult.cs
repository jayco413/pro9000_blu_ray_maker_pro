namespace BluRayMakerPro9000.AppSupport.Credentials
{
    /// <summary>
    /// The outcome of one <c>secret-tool</c> run. <see cref="Output"/> may hold a secret: never log it.
    /// </summary>
    /// <param name="Started">Whether the program could be started (false when <c>secret-tool</c> is not installed).</param>
    /// <param name="ExitCode">The exit code; 0 means a secret was found.</param>
    /// <param name="Output">What the program wrote to standard output.</param>
    public sealed record SecretToolResult(bool Started, int ExitCode, string Output);
}
