using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Safety;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Data.Postgres.Deployment;
using BluRayMakerPro9000.Data.Postgres.Export;
using BluRayMakerPro9000.Data.Postgres.Repositories;
using Npgsql;

namespace BluRayMakerPro9000.Cli.Infrastructure
{
    /// <summary>
    /// Runs a verb and turns known failures into exit codes and messages (no stack traces, no secrets).
    /// </summary>
    public static class CliErrorHandler
    {
        /// <summary>Runs <paramref name="verb"/>, mapping exceptions to <see cref="ExitCodes"/>.</summary>
        public static async Task<int> RunAsync(CliOutput output, Func<Task<int>> verb)
        {
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(verb);
            try
            {
                return await verb().ConfigureAwait(false);
            }
            catch (StudioConfigurationException exception)
            {
                output.Failure(ExitCodes.EnvironmentMissing, exception.Message);
                return ExitCodes.EnvironmentMissing;
            }
            catch (StudioValidationException exception)
            {
                output.Failure(ExitCodes.ValidationFailed, exception.Message, exception.Issues.Select(issue => (object)issue));
                return ExitCodes.ValidationFailed;
            }
            catch (Exception exception) when (exception is StudioCommandException or ReadOnlySourceException or ProjectImportException or ProjectExportFormatException)
            {
                output.Failure(ExitCodes.ValidationFailed, exception.Message);
                return ExitCodes.ValidationFailed;
            }
            catch (FormatException exception)
            {
                output.Failure(ExitCodes.UsageError, exception.Message);
                return ExitCodes.UsageError;
            }
            catch (Exception exception) when (exception is NpgsqlException or StudioSchemaException or ConcurrencyConflictException or StudioRecordNotFoundException or TimeoutException)
            {
                // Npgsql messages name the server and the SQL error, never the password.
                string detail = exception is PostgresException postgres && !string.IsNullOrWhiteSpace(postgres.Detail)
                    ? $"{exception.Message} ({postgres.Detail})"
                    : exception.Message;
                output.Failure(ExitCodes.DatabaseError, detail);
                return ExitCodes.DatabaseError;
            }
            catch (OperationCanceledException)
            {
                output.Failure(ExitCodes.StageFailed, "cancelled");
                return ExitCodes.StageFailed;
            }
        }
    }
}
