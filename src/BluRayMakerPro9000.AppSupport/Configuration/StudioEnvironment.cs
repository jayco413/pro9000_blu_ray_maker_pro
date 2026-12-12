using BluRayMakerPro9000.AppSupport.Environment;

namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// Environment selection. The executables never pick an environment themselves: <c>DOTNET_ENVIRONMENT</c> must
    /// name one of the five configured environments (STUDIO_DATABASE_GUIDELINES.md section 1).
    /// </summary>
    public static class StudioEnvironment
    {
        /// <summary>The variable that selects the environment.</summary>
        public const string VariableName = "DOTNET_ENVIRONMENT";

        /// <summary>The production environment name.</summary>
        public const string Production = "Production";

        /// <summary>Gets the accepted environment names.</summary>
        public static IReadOnlyList<string> Names { get; } = ["LocalDevelopment", "Development", "Test", "Staging", Production];

        /// <summary>Returns the selected environment name, in its canonical spelling.</summary>
        /// <exception cref="StudioConfigurationException">The variable is missing or names no known environment.</exception>
        public static string Resolve(IEnvironmentReader environment)
        {
            ArgumentNullException.ThrowIfNull(environment);
            string? value = environment.GetVariable(VariableName);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new StudioConfigurationException(
                    $"{VariableName} is not set. Set it to one of {string.Join(", ", Names)} (for example: $env:{VariableName}='Development').");
            }

            return Names.FirstOrDefault(name => string.Equals(name, value.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new StudioConfigurationException($"{VariableName}='{value}' is not one of {string.Join(", ", Names)}.");
        }
    }
}
