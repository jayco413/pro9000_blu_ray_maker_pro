using BluRayMakerPro9000.Cli.Infrastructure;

namespace BluRayMakerPro9000.Cli
{
    /// <summary>
    /// Entry point of <c>bdmaker</c>, the Blu Ray Maker Pro 9000 command line.
    /// </summary>
    public static class Program
    {
        /// <summary>Runs one command and returns its exit code.</summary>
        /// <param name="args">The command line.</param>
        /// <returns>The process exit code (see <see cref="ExitCodes"/>).</returns>
        public static Task<int> Main(string[] args)
        {
            return CliApplication.RunAsync(CliContext.ForProcess(), args, CancellationToken.None);
        }
    }
}
