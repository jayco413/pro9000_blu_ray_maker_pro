using System.CommandLine;
using BluRayMakerPro9000.AppSupport;

namespace BluRayMakerPro9000.Cli.Infrastructure
{
    /// <summary>
    /// One verb invocation: the parsed command line, the output, the context and the runtime.
    /// </summary>
    /// <param name="Result">The parse result (read option values from it).</param>
    /// <param name="Output">Where results go.</param>
    /// <param name="Context">The process context.</param>
    /// <param name="Runtime">The runtime over the loaded settings.</param>
    /// <param name="CancellationToken">Cancelled by Ctrl+C.</param>
    public sealed record VerbRun(ParseResult Result, CliOutput Output, CliContext Context, StudioRuntime Runtime, CancellationToken CancellationToken)
    {
        /// <summary>Gets an option's value.</summary>
        public T? Get<T>(Option<T> option) => Result.GetValue(option);

        /// <summary>Gets a required option's value.</summary>
        public T Require<T>(Option<T> option) => Result.GetRequiredValue(option);
    }
}
