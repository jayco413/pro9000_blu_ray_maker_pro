namespace BluRayMakerPro9000.AppSupport.Credentials
{
    /// <summary>
    /// Runs the libsecret <c>secret-tool</c> program. Abstracted so <see cref="SecretToolSecretSource"/> can be tested
    /// without a keyring.
    /// </summary>
    public interface ISecretToolRunner
    {
        /// <summary>
        /// Runs <paramref name="fileName"/> with an argument list (never a shell string) and returns its outcome. Never
        /// throws for a program that is missing or fails to start.
        /// </summary>
        SecretToolResult Run(string fileName, IReadOnlyList<string> arguments);
    }
}
