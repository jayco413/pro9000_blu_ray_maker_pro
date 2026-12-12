namespace BluRayMakerPro9000.AppSupport.Credentials
{
    /// <summary>
    /// Reads a secret from the freedesktop Secret Service (GNOME Keyring, KWallet) through libsecret's
    /// <c>secret-tool lookup service bluray-maker-pro-9000 target &lt;target&gt;</c>. Store it once with
    /// <c>secret-tool store --label='Blu Ray Maker Pro 9000 &lt;target&gt;' service bluray-maker-pro-9000 target &lt;target&gt;</c>.
    /// Returns <c>null</c> when the secret is not there or <c>secret-tool</c> is not installed. The secret goes to the
    /// caller only.
    /// </summary>
    public sealed class SecretToolSecretSource : ISecretSource
    {
        /// <summary>The value of the <c>service</c> attribute every secret is stored under.</summary>
        public const string ServiceName = "bluray-maker-pro-9000";

        private const string Program = "secret-tool";

        private readonly ISecretToolRunner _runner;

        /// <summary>Creates a source that runs the real <c>secret-tool</c>.</summary>
        public SecretToolSecretSource()
            : this(new SystemSecretToolRunner())
        {
        }

        /// <summary>Creates a source over the given runner (a fake in tests).</summary>
        public SecretToolSecretSource(ISecretToolRunner runner)
        {
            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <summary>Builds the <c>secret-tool store</c> command that saves the secret for <paramref name="target"/>.</summary>
        public static string StoreCommand(string target)
        {
            return $"secret-tool store --label='Blu Ray Maker Pro 9000 {target}' service {ServiceName} target {target}";
        }

        /// <inheritdoc />
        public string? ReadSecret(string target)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(target);
            SecretToolResult result = _runner.Run(Program, ["lookup", "service", ServiceName, "target", target]);
            if (!result.Started || result.ExitCode != 0)
            {
                return null;
            }

            // secret-tool prints the secret as is; tolerate a single trailing line break.
            string secret = result.Output;
            if (secret.EndsWith("\r\n", StringComparison.Ordinal))
            {
                secret = secret[..^2];
            }
            else if (secret.EndsWith('\n'))
            {
                secret = secret[..^1];
            }

            return secret.Length == 0 ? null : secret;
        }
    }
}
