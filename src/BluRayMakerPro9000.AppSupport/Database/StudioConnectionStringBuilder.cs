using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Credentials;
using BluRayMakerPro9000.AppSupport.Identity;
using Npgsql;

namespace BluRayMakerPro9000.AppSupport.Database
{
    /// <summary>
    /// Builds the studio connection string at run time from configuration, the credential store and the actor:
    /// TLS required, application name set, the studio schema on the search path, the actor as the session setting
    /// <c>bluray_studio.actor</c> (read by partial 020's audit trigger). The result holds a password: never log it.
    /// </summary>
    public static class StudioConnectionStringBuilder
    {
        /// <summary>Builds the connection string.</summary>
        /// <exception cref="StudioConfigurationException">Settings are missing or the credential is not stored.</exception>
        public static string Build(StudioDatabaseOptions options, ISecretSource secrets, ActorIdentity actor, string applicationName)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(secrets);
            ArgumentNullException.ThrowIfNull(actor);
            IReadOnlyList<string> problems = options.Validate();
            if (problems.Count > 0)
            {
                throw new StudioConfigurationException(string.Join(" ", problems));
            }

            string password = secrets.ReadSecret(options.CredentialTarget)
                ?? throw new StudioConfigurationException(
                    $"The password for {options.Username} is not in Windows Credential Manager as generic credential "
                    + $"'{options.CredentialTarget}' ({StudioDatabaseOptions.SectionName}:{nameof(StudioDatabaseOptions.CredentialTarget)}).");
            return new NpgsqlConnectionStringBuilder
            {
                Host = options.Host,
                Port = options.Port,
                Database = options.Database,
                Username = options.Username,
                Password = password,
                SearchPath = options.Schema,
                SslMode = options.RequireTls ? SslMode.Require : SslMode.Prefer,
                ApplicationName = applicationName,
                IncludeErrorDetail = true,
                Timeout = 15,
                CommandTimeout = options.CommandTimeoutSeconds,
                Options = $"-c bluray_studio.actor={actor.Value}",
            }.ConnectionString;
        }

        /// <summary>Describes the target without credentials, from settings alone (no secret is read).</summary>
        public static string Describe(StudioDatabaseOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            return $"postgresql://{options.Username}@{options.Host}:{options.Port}/{options.Database} (schema {options.Schema}, "
                + $"TLS {(options.RequireTls ? "required" : "preferred")})";
        }
    }
}
