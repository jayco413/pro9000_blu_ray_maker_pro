using BluRayMakerPro9000.AppSupport.Credentials;

namespace BluRayMakerPro9000.AppSupport.Tests
{
    public class SecretToolSecretSourceTests
    {
        private sealed class FakeRunner : ISecretToolRunner
        {
            public SecretToolResult Result { get; set; } = new(true, 0, "s3cret");

            public List<(string File, IReadOnlyList<string> Arguments)> Calls { get; } = [];

            public SecretToolResult Run(string fileName, IReadOnlyList<string> arguments)
            {
                Calls.Add((fileName, arguments));
                return Result;
            }
        }

        [Fact]
        public void LookupUsesAnArgumentListWithTheServiceAndTarget()
        {
            FakeRunner runner = new();

            string? secret = new SecretToolSecretSource(runner).ReadSecret("bdmaker-dev-db");

            Assert.Equal("s3cret", secret);
            (string file, IReadOnlyList<string> arguments) = Assert.Single(runner.Calls);
            Assert.Equal("secret-tool", file);
            Assert.Equal(["lookup", "service", "bluray-maker-pro-9000", "target", "bdmaker-dev-db"], arguments);
        }

        [Theory]
        [InlineData("pw\n", "pw")]
        [InlineData("pw\r\n", "pw")]
        [InlineData("pw", "pw")]
        [InlineData("p w\n\n", "p w\n")]
        public void OneTrailingLineBreakIsRemoved(string output, string expected)
        {
            Assert.Equal(expected, new SecretToolSecretSource(new FakeRunner { Result = new SecretToolResult(true, 0, output) }).ReadSecret("t"));
        }

        [Theory]
        [InlineData(true, 1, "")]
        [InlineData(false, -1, "")]
        [InlineData(true, 0, "")]
        [InlineData(true, 0, "\n")]
        [InlineData(true, 1, "leaked-on-failure")]
        public void NotFoundMissingToolOrEmptyOutputIsNull(bool started, int exitCode, string output)
        {
            Assert.Null(new SecretToolSecretSource(new FakeRunner { Result = new SecretToolResult(started, exitCode, output) }).ReadSecret("t"));
        }

        [Fact]
        public void ABlankTargetIsRefused()
        {
            Assert.Throws<ArgumentException>(() => new SecretToolSecretSource(new FakeRunner()).ReadSecret(" "));
        }

        [Fact]
        public void TheRealRunnerReportsAMissingProgramInsteadOfThrowing()
        {
            SecretToolResult result = new SystemSecretToolRunner().Run("bdmaker-no-such-program-" + Guid.NewGuid().ToString("N"), ["x"]);

            Assert.False(result.Started);
            Assert.Equal(string.Empty, result.Output);
        }

        [Fact]
        public void TheStoreCommandCarriesTheServiceAndTarget()
        {
            Assert.Equal(
                "secret-tool store --label='Blu Ray Maker Pro 9000 bdmaker-db' service bluray-maker-pro-9000 target bdmaker-db",
                SecretToolSecretSource.StoreCommand("bdmaker-db"));
        }

        [Fact]
        public void ThePlatformPicksTheMatchingSource()
        {
            Assert.IsType<WindowsCredentialSecretSource>(PlatformSecretSource.Create(true));
            Assert.IsType<SecretToolSecretSource>(PlatformSecretSource.Create(false));
            Assert.IsType(OperatingSystem.IsWindows() ? typeof(WindowsCredentialSecretSource) : typeof(SecretToolSecretSource), PlatformSecretSource.Create());
        }

        [Fact]
        public void MissingCredentialMessagesAreAccuratePerPlatform()
        {
            string windows = PlatformSecretSource.DescribeMissing("bdmaker-db", isWindows: true);
            string linux = PlatformSecretSource.DescribeMissing("bdmaker-db", isWindows: false);

            Assert.Contains("Windows Credential Manager", windows, StringComparison.Ordinal);
            Assert.DoesNotContain("secret-tool", windows, StringComparison.Ordinal);
            Assert.Contains("secret-tool store --label=", linux, StringComparison.Ordinal);
            Assert.Contains("service bluray-maker-pro-9000 target bdmaker-db", linux, StringComparison.Ordinal);
            Assert.DoesNotContain("Windows", linux, StringComparison.Ordinal);
        }
    }
}
