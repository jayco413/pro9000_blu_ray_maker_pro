using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Safety;

namespace BluRayMakerPro9000.Cli.Infrastructure
{
    /// <summary>
    /// Applies <see cref="ProductionDatabaseGuard"/> to write-capable verbs before any credential is read or any
    /// connection is opened.
    /// </summary>
    public static class WriteGuard
    {
        /// <summary>Returns <c>null</c> when the verb may write, else the exit code after reporting the refusal.</summary>
        public static int? Refuse(CliOutput output, StudioSettings settings, string? confirmDatabase)
        {
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(settings);
            string? refusal = ProductionDatabaseGuard.CheckWrite(settings.EnvironmentName, settings.Database.Database, confirmDatabase, settings.Database.ProductionDatabase);
            if (refusal is null)
            {
                return null;
            }

            output.Failure(ExitCodes.UsageError, refusal);
            return ExitCodes.UsageError;
        }
    }
}
