using BluRayMakerPro9000.AppSupport.Environment;

namespace BluRayMakerPro9000.AppSupport.Tests.Fakes
{
    internal sealed class FakeEnvironment : IEnvironmentReader
    {
        public Dictionary<string, string> Variables { get; } = new(StringComparer.OrdinalIgnoreCase);

        public string UserName { get; init; } = "someone";

        public string MachineName { get; init; } = "WORKSTATION";

        public string? GetVariable(string name) => Variables.TryGetValue(name, out string? value) ? value : null;

        public string ExpandVariables(string text)
        {
            foreach ((string name, string value) in Variables)
            {
                text = text.Replace($"%{name}%", value, StringComparison.OrdinalIgnoreCase);
            }

            return text;
        }
    }
}
