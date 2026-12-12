namespace BluRayMakerPro9000.AppSupport.Environment
{
    /// <summary>
    /// Reads the process environment (variables, user, machine), so tests can substitute it.
    /// </summary>
    public interface IEnvironmentReader
    {
        /// <summary>Gets the Windows user name.</summary>
        string UserName { get; }

        /// <summary>Gets the machine name.</summary>
        string MachineName { get; }

        /// <summary>Returns an environment variable, or <c>null</c>.</summary>
        string? GetVariable(string name);

        /// <summary>Expands <c>%VARIABLE%</c> references.</summary>
        string ExpandVariables(string text);
    }
}
