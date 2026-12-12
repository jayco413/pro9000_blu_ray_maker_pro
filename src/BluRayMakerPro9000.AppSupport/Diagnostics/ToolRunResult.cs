namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// The outcome of running an external tool.
    /// </summary>
    /// <param name="ExitCode">The exit code (-1 when the tool could not start or timed out; some tools also exit -1).</param>
    /// <param name="StandardOutput">Everything written to standard output.</param>
    /// <param name="StandardError">Everything written to standard error, or why the tool could not run.</param>
    /// <param name="CouldNotRun">Whether the tool could not be started or was stopped at the time limit.</param>
    public sealed record ToolRunResult(int ExitCode, string StandardOutput, string StandardError, bool CouldNotRun = false);
}
