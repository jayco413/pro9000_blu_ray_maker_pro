using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace BluRayMakerPro9000.AppSupport.Credentials
{
    /// <summary>
    /// Runs a program as a child process with <see cref="ProcessStartInfo.ArgumentList"/> (no shell). Standard error is
    /// discarded and the output is returned to the caller only.
    /// </summary>
    public sealed class SystemSecretToolRunner : ISecretToolRunner
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        /// <inheritdoc />
        public SecretToolResult Run(string fileName, IReadOnlyList<string> arguments)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
            ArgumentNullException.ThrowIfNull(arguments);
            ProcessStartInfo startInfo = new(fileName)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
            };
            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            try
            {
                using Process process = new() { StartInfo = startInfo };
                process.Start();
                process.StandardInput.Close();
                process.ErrorDataReceived += static (_, _) => { };
                process.BeginErrorReadLine();
                string output = process.StandardOutput.ReadToEnd();
                if (!process.WaitForExit(Timeout))
                {
                    process.Kill(entireProcessTree: true);
                    return new SecretToolResult(true, -1, string.Empty);
                }

                process.WaitForExit();
                return new SecretToolResult(true, process.ExitCode, output);
            }
            catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException)
            {
                return new SecretToolResult(false, -1, string.Empty);
            }
        }
    }
}
