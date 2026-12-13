using BluRayMakerPro9000.AppSupport.Environment;

namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// Environment selection. The executables never pick an environment themselves: <c>DOTNET_ENVIRONMENT</c> or,
    /// when that is not set, <c>BDMAKER_ENVIRONMENT</c> must name one of the five configured environments
    /// (STUDIO_DATABASE_GUIDELINES.md section 1). <c>BDMAKER_ENVIRONMENT</c> is read only by this product, so it is
    /// the one to set for a whole user account; <c>DOTNET_ENVIRONMENT</c> is shared by every .NET program and is for
    /// one process (a script, a test, a debug profile), where it wins.
    /// </summary>
    public static class StudioEnvironment
    {
        /// <summary>The variable that selects the environment for one process; it wins over <see cref="AppVariableName"/>.</summary>
        public const string VariableName = "DOTNET_ENVIRONMENT";

        /// <summary>The product's own variable, read when <see cref="VariableName"/> is not set (safe to set per user).</summary>
        public const string AppVariableName = "BDMAKER_ENVIRONMENT";

        /// <summary>The production environment name.</summary>
        public const string Production = "Production";

        /// <summary>Gets the accepted environment names.</summary>
        public static IReadOnlyList<string> Names { get; } = ["LocalDevelopment", "Development", "Test", "Staging", Production];

        /// <summary>Returns the selected environment name, in its canonical spelling.</summary>
        /// <exception cref="StudioConfigurationException">The variable is missing or names no known environment.</exception>
        public static string Resolve(IEnvironmentReader environment)
        {
            ArgumentNullException.ThrowIfNull(environment);
            string variable = VariableName;
            string? value = environment.GetVariable(variable);
            if (string.IsNullOrWhiteSpace(value))
            {
                variable = AppVariableName;
                value = environment.GetVariable(variable);
            }

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new StudioConfigurationException(
                    $"{AppVariableName} is not set (nor {VariableName}). Set it to one of {string.Join(", ", Names)} "
                    + $"(for example, for your account: [Environment]::SetEnvironmentVariable('{AppVariableName}', 'Development', 'User')).");
            }

            return Names.FirstOrDefault(name => string.Equals(name, value.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new StudioConfigurationException($"{variable}='{value}' is not one of {string.Join(", ", Names)}.");
        }
    }
}
