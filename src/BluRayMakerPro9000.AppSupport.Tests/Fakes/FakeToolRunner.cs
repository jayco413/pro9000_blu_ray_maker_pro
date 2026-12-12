using BluRayMakerPro9000.AppSupport.Diagnostics;

namespace BluRayMakerPro9000.AppSupport.Tests.Fakes
{
    internal sealed class FakeToolRunner : IToolRunner
    {
        public Func<string, IReadOnlyList<string>, ToolRunResult> Handler { get; set; } = (_, _) => new ToolRunResult(0, "tool version 1.0\n", string.Empty);

        public List<(string File, IReadOnlyList<string> Arguments)> Calls { get; } = [];

        public Task<ToolRunResult> RunAsync(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken)
        {
            Calls.Add((fileName, arguments));
            return Task.FromResult(Handler(fileName, arguments));
        }
    }
}
