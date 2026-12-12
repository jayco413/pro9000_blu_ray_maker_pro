using BluRayMakerPro9000.AppSupport.Credentials;

namespace BluRayMakerPro9000.AppSupport.Tests.Fakes
{
    internal sealed class FakeSecrets : ISecretSource
    {
        public Dictionary<string, string> Secrets { get; } = [];

        public string? ReadSecret(string target) => Secrets.TryGetValue(target, out string? secret) ? secret : null;
    }
}
