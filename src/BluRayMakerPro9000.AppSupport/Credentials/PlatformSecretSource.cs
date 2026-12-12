namespace BluRayMakerPro9000.AppSupport.Credentials
{
    /// <summary>
    /// Chooses the credential store of the operating system the process runs on.
    /// </summary>
    public static class PlatformSecretSource
    {
        /// <summary>Creates the Windows Credential Manager source on Windows and the libsecret source everywhere else.</summary>
        public static ISecretSource Create()
        {
            return Create(OperatingSystem.IsWindows());
        }

        /// <summary>Creates the source for Windows or for the other platforms.</summary>
        public static ISecretSource Create(bool isWindows)
        {
            return isWindows ? new WindowsCredentialSecretSource() : new SecretToolSecretSource();
        }

        /// <summary>Describes where the credential for <paramref name="target"/> is expected, for messages (no secret).</summary>
        public static string DescribeMissing(string target, bool isWindows)
        {
            return isWindows
                ? $"generic credential '{target}' is not in Windows Credential Manager"
                : $"secret '{target}' is not in the Secret Service keyring or secret-tool (libsecret-tools) is not installed; "
                    + $"store it with: {SecretToolSecretSource.StoreCommand(target)}";
        }

        /// <summary>Describes a credential that was found, for messages (no secret).</summary>
        public static string DescribePresent(string target, bool isWindows)
        {
            return isWindows ? $"generic credential '{target}' present" : $"secret '{target}' present in the Secret Service keyring";
        }
    }
}
