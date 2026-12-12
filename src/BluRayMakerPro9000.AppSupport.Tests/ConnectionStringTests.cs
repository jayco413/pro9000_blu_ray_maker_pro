using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Credentials;
using BluRayMakerPro9000.AppSupport.Database;
using BluRayMakerPro9000.AppSupport.Identity;
using BluRayMakerPro9000.AppSupport.Tests.Fakes;
using Npgsql;

namespace BluRayMakerPro9000.AppSupport.Tests
{
    public class ConnectionStringTests
    {
        private const string FakeSecret = "fake-secret-for-tests-only";

        private static StudioDatabaseOptions Options() => new()
        {
            Host = "db.example.test",
            Database = "bdmaker_dev",
            Username = "bdmaker_dev",
            Schema = "studio",
            CredentialTarget = "bdmaker-dev-db",
        };

        [Fact]
        public void BuildsATlsConnectionWithSchemaApplicationAndActor()
        {
            FakeSecrets secrets = new();
            secrets.Secrets["bdmaker-dev-db"] = FakeSecret;

            NpgsqlConnectionStringBuilder builder = new(StudioConnectionStringBuilder.Build(
                Options(), secrets, ActorIdentity.ForUser("someone", "WORKSTATION", "cli"), "bdmaker"));

            Assert.Equal(SslMode.Require, builder.SslMode);
            Assert.Equal("bdmaker", builder.ApplicationName);
            Assert.Equal("studio", builder.SearchPath);
            Assert.Equal("-c bluray_studio.actor=someone@WORKSTATION:cli", builder.Options);
            Assert.Equal(FakeSecret, builder.Password);
        }

        [Fact]
        public void AMissingCredentialNamesTheTargetNotASecret()
        {
            StudioConfigurationException exception = Assert.Throws<StudioConfigurationException>(() => StudioConnectionStringBuilder.Build(
                Options(), new FakeSecrets(), ActorIdentity.ForAgent("s1"), "bdmaker"));

            Assert.Contains("'bdmaker-dev-db'", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void IncompleteSettingsAreRefusedBeforeTheCredentialIsRead()
        {
            FakeSecrets secrets = new();
            secrets.Secrets[string.Empty] = FakeSecret;

            StudioConfigurationException exception = Assert.Throws<StudioConfigurationException>(() => StudioConnectionStringBuilder.Build(
                new StudioDatabaseOptions(), secrets, ActorIdentity.ForAgent("s1"), "bdmaker"));

            Assert.DoesNotContain(FakeSecret, exception.Message, StringComparison.Ordinal);
            Assert.Contains("StudioDatabase:Host", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void DescriptionsCarryNoCredential()
        {
            Assert.Equal(
                "postgresql://bdmaker_dev@db.example.test:5432/bdmaker_dev (schema studio, TLS required)",
                StudioConnectionStringBuilder.Describe(Options()));
        }

        [Theory]
        [InlineData(new byte[] { 0x61, 0x00, 0x62, 0x00 }, "ab")]
        [InlineData(new byte[] { 0x61, 0x62, 0x63 }, "abc")]
        [InlineData(new byte[] { 0xC3, 0xA9, 0x61, 0x62 }, "\u00e9ab")]
        public void CredentialBlobsDecodeAsUtf16OrUtf8(byte[] blob, string expected)
        {
            Assert.Equal(expected, WindowsCredentialSecretSource.Decode(blob));
        }

        [Fact]
        public void AnAbsentCredentialReadsAsNull()
        {
            Assert.Null(new WindowsCredentialSecretSource().ReadSecret("bdmaker-test-target-that-does-not-exist-" + Guid.NewGuid().ToString("N")));
        }
    }
}
