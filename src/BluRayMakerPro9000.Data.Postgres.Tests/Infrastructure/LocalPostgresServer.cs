using System.Net;
using Npgsql;

namespace BluRayMakerPro9000.Data.Postgres.Tests.Infrastructure
{
    /// <summary>
    /// The local, disposable PostgreSQL server the integration tests use: WSL Ubuntu's PostgreSQL on 127.0.0.1:5432,
    /// role <c>bdstudio_test</c> (scripts/wsl/setup-local-test-postgres.sh). Override with the environment variable
    /// <c>BDMAKER_TEST_POSTGRES</c> (a connection string); any host other than loopback is refused.
    /// </summary>
    internal static class LocalPostgresServer
    {
        public const string EnvironmentVariable = "BDMAKER_TEST_POSTGRES";

        public const string DefaultConnectionString = "Host=127.0.0.1;Port=5432;Username=bdstudio_test;Database=postgres;Timeout=3;Pooling=false";

        private static readonly Lazy<string?> SkipReasonValue = new(Probe);

        /// <summary>Gets why integration tests are skipped, or <c>null</c> when the server answered.</summary>
        public static string? SkipReason => SkipReasonValue.Value;

        /// <summary>Gets the administrative connection string (database <c>postgres</c>), after the loopback check.</summary>
        public static string AdminConnectionString()
        {
            string connectionString = Environment.GetEnvironmentVariable(EnvironmentVariable) is { Length: > 0 } configured
                ? configured
                : DefaultConnectionString;
            RequireLoopback(connectionString);
            return connectionString;
        }

        /// <summary>
        /// Refuses any connection string whose host is not the loopback interface: tests never touch a
        /// shared database server.
        /// </summary>
        /// <exception cref="InvalidOperationException">The host is not loopback.</exception>
        public static void RequireLoopback(string connectionString)
        {
            string host = new NpgsqlConnectionStringBuilder(connectionString).Host ?? string.Empty;
            bool loopback = host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || (IPAddress.TryParse(host, out IPAddress? address) && IPAddress.IsLoopback(address));
            if (!loopback || host.Contains(',', StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Refusing to run database tests against host '{host}': integration tests use a local loopback PostgreSQL only "
                    + $"(127.0.0.1). Unset {EnvironmentVariable} or point it at 127.0.0.1.");
            }
        }

        private static string? Probe()
        {
            string connectionString;
            try
            {
                connectionString = AdminConnectionString();
            }
            catch (InvalidOperationException)
            {
                // Not a skip: the fixture throws the refusal so every test fails visibly.
                return null;
            }

            try
            {
                using NpgsqlConnection connection = new(connectionString);
                connection.Open();
                return null;
            }
            catch (Exception exception) when (exception is NpgsqlException or InvalidOperationException or TimeoutException)
            {
                NpgsqlConnectionStringBuilder builder = new(connectionString);
                return $"Local PostgreSQL at {builder.Host}:{builder.Port} as {builder.Username} is not reachable ({exception.GetType().Name}: "
                    + $"{exception.Message}). Start it with: wsl -d Ubuntu -u root -- bash scripts/wsl/setup-local-test-postgres.sh";
            }
        }
    }
}
