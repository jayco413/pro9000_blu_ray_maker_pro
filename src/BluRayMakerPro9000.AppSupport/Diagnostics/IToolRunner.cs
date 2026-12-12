namespace BluRayMakerPro9000.AppSupport.Diagnostics
{
    /// <summary>
    /// Runs an external tool with an argument list (never a shell string).
    /// </summary>
    public interface IToolRunner
    {
        /// <summary>Runs <paramref name="fileName"/> and captures its output; never throws for a tool that fails to start.</summary>
        Task<ToolRunResult> RunAsync(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken);
    }
}
