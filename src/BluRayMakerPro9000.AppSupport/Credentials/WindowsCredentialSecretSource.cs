using System.Runtime.InteropServices;
using System.Text;

namespace BluRayMakerPro9000.AppSupport.Credentials
{
    /// <summary>
    /// Reads a generic credential's secret from Windows Credential Manager through <c>CredReadW</c>
    /// (INFRASTRUCTURE_CREDENTIALS_GUIDELINES.md section 2). The secret goes to the caller only.
    /// </summary>
    public sealed class WindowsCredentialSecretSource : ISecretSource
    {
        private const uint GenericCredentialType = 1;

        /// <inheritdoc />
        public string? ReadSecret(string target)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(target);
            if (!OperatingSystem.IsWindows())
            {
                return null;
            }

            if (!CredRead(target, GenericCredentialType, 0, out IntPtr pointer))
            {
                return null;
            }

            try
            {
                NativeCredential credential = Marshal.PtrToStructure<NativeCredential>(pointer);
                if (credential.CredentialBlob == IntPtr.Zero || credential.CredentialBlobSize == 0)
                {
                    return null;
                }

                byte[] blob = new byte[credential.CredentialBlobSize];
                Marshal.Copy(credential.CredentialBlob, blob, 0, blob.Length);
                try
                {
                    return Decode(blob);
                }
                finally
                {
                    Array.Clear(blob);
                }
            }
            finally
            {
                CredFree(pointer);
            }
        }

        /// <summary>
        /// <c>cmdkey</c> and <c>CredWrite</c> store UTF-16; a blob written as UTF-8 by another tool has an odd length or
        /// a non-zero second byte, and is decoded as UTF-8.
        /// </summary>
        internal static string Decode(byte[] blob)
        {
            bool looksUtf16 = blob.Length % 2 == 0 && blob.Length >= 2 && blob[1] == 0;
            return looksUtf16 ? Encoding.Unicode.GetString(blob) : Encoding.UTF8.GetString(blob);
        }

        // DllImport rather than LibraryImport: the source-generated form needs unsafe code enabled for the project.
        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CredRead(string target, uint type, uint reservedFlag, out IntPtr credential);

        [DllImport("advapi32.dll", EntryPoint = "CredFree")]
        private static extern void CredFree(IntPtr buffer);
    }
}
