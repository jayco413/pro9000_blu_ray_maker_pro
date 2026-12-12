using BluRayMakerPro9000.AppSupport.Configuration;

namespace BluRayMakerPro9000.AppSupport.Safety
{
    /// <summary>
    /// Decides whether a write-capable command may touch the target database. Production (the database named by
    /// <see cref="StudioDatabaseOptions.ProductionDatabase"/>, or any database while <c>DOTNET_ENVIRONMENT=Production</c>)
    /// is written only with <c>DOTNET_ENVIRONMENT=Production</c> and <c>--confirm-database &lt;name&gt;</c> naming that
    /// database (SOLUTION_ARCHITECTURE_GUIDELINES.md section 5; STUDIO_DATABASE_GUIDELINES.md section 1).
    /// </summary>
    public static class ProductionDatabaseGuard
    {
        /// <summary>The production database name used when none is configured.</summary>
        public const string DefaultProductionDatabaseName = "bdmaker";

        /// <summary>Returns <c>null</c> when the write may go ahead, else why it is refused.</summary>
        /// <param name="environmentName">The selected environment.</param>
        /// <param name="databaseName">The configured target database.</param>
        /// <param name="confirmedDatabase">The value of <c>--confirm-database</c>, if given.</param>
        /// <param name="productionDatabaseName">The production database name (empty means <see cref="DefaultProductionDatabaseName"/>).</param>
        public static string? CheckWrite(string environmentName, string databaseName, string? confirmedDatabase, string? productionDatabaseName = null)
        {
            string production = string.IsNullOrWhiteSpace(productionDatabaseName) ? DefaultProductionDatabaseName : productionDatabaseName.Trim();
            bool isProductionDatabase = string.Equals(databaseName?.Trim(), production, StringComparison.OrdinalIgnoreCase);
            bool isProductionEnvironment = string.Equals(environmentName, StudioEnvironment.Production, StringComparison.OrdinalIgnoreCase);
            if (!isProductionDatabase && !isProductionEnvironment)
            {
                return null;
            }

            if (!isProductionEnvironment)
            {
                return $"Refusing to write the production database '{databaseName}' from environment '{environmentName}': "
                    + $"production writes need DOTNET_ENVIRONMENT=Production and --confirm-database {databaseName}.";
            }

            if (!string.Equals(confirmedDatabase?.Trim(), databaseName?.Trim(), StringComparison.Ordinal))
            {
                return $"Refusing to write '{databaseName}' in the Production environment without --confirm-database {databaseName}. "
                    + "Production writes need the user's explicit authorization.";
            }

            return null;
        }
    }
}
