namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// Where the studio database is (configuration section <c>StudioDatabase</c>). The password is never configured:
    /// <see cref="CredentialTarget"/> names the stored credential that holds it (a Windows Credential Manager generic
    /// credential, or a libsecret item on Linux).
    /// </summary>
    public sealed class StudioDatabaseOptions
    {
        /// <summary>The configuration section name.</summary>
        public const string SectionName = "StudioDatabase";

        /// <summary>Gets or sets the DataManager provider name (only <c>PostgreSql</c> is supported).</summary>
        public string Provider { get; set; } = "PostgreSql";

        /// <summary>Gets or sets the server host.</summary>
        public string Host { get; set; } = string.Empty;

        /// <summary>Gets or sets the server port.</summary>
        public int Port { get; set; } = 5432;

        /// <summary>Gets or sets the database name.</summary>
        public string Database { get; set; } = string.Empty;

        /// <summary>Gets or sets the login role.</summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>Gets or sets the studio schema.</summary>
        public string Schema { get; set; } = "studio";

        /// <summary>Gets or sets the credential target holding the password.</summary>
        public string CredentialTarget { get; set; } = string.Empty;

        /// <summary>Gets or sets whether TLS is required (keep it on for any server reached over a network).</summary>
        public bool RequireTls { get; set; } = true;

        /// <summary>
        /// Gets or sets the name of the production database. Writes to it are refused outside the Production environment
        /// and need <c>--confirm-database</c> inside it, whatever environment file points at it.
        /// </summary>
        public string ProductionDatabase { get; set; } = "bdmaker";

        /// <summary>Gets or sets the role partial 090 grants to when deploying, if not the login itself.</summary>
        public string? EditorRole { get; set; }

        /// <summary>Gets or sets the command timeout in seconds.</summary>
        public int CommandTimeoutSeconds { get; set; } = 300;

        /// <summary>Lists what is missing or invalid, as <c>StudioDatabase:Key</c> messages.</summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> problems = [];
            foreach ((string key, string value) in new[]
            {
                (nameof(Host), Host), (nameof(Database), Database), (nameof(Username), Username),
                (nameof(Schema), Schema), (nameof(CredentialTarget), CredentialTarget),
            })
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    problems.Add($"{SectionName}:{key} must be configured.");
                }
            }

            if (Port is <= 0 or > 65535)
            {
                problems.Add($"{SectionName}:{nameof(Port)} must be a TCP port.");
            }

            return problems;
        }
    }
}
