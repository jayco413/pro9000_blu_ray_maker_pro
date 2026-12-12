using System.ComponentModel;
using System.Diagnostics;

namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// Runs tools as child processes with <see cref="ProcessStartInfo.ArgumentList"/>, no shell, no window.
    /// </summary>
    public sealed class SystemToolRunner : IToolRunner
    {
        /// <inheritdoc />
        public async Task<ToolRunResult> RunAsync(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken)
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
            };
            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using Process process = new() { StartInfo = startInfo };
            try
            {
                process.Start();
            }
            catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
            {
                return new ToolRunResult(-1, string.Empty, $"could not start: {exception.Message}", CouldNotRun: true);
            }

            process.StandardInput.Close();
            Task<string> output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> error = process.StandardError.ReadToEndAsync(cancellationToken);
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(timeout);
            try
            {
                await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                process.Kill(entireProcessTree: true);
                return new ToolRunResult(-1, string.Empty, $"timed out after {timeout.TotalSeconds:0} s", CouldNotRun: true);
            }

            return new ToolRunResult(process.ExitCode, await output.ConfigureAwait(false), await error.ConfigureAwait(false));
        }
    }
}
