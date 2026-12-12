using BluRayMakerPro9000.AppSupport.Environment;

namespace BluRayMakerPro9000.AppSupport.Configuration
{
    /// <summary>
    /// The per-user folders of the studio: configuration overrides and default workspaces. Windows uses
    /// <c>%APPDATA%</c> and <c>%LOCALAPPDATA%</c>; Linux follows the XDG base directories (<c>$XDG_CONFIG_HOME</c>,
    /// <c>$XDG_DATA_HOME</c>, falling back to <c>~/.config</c> and <c>~/.local/share</c>).
    /// </summary>
    public static class StudioUserDirectories
    {
        /// <summary>The folder name used below the per-user base folders.</summary>
        public const string ApplicationFolderName = "BluRayMakerPro9000";

        /// <summary>Returns the per-user configuration folder, or <c>null</c> when the base folder cannot be determined.</summary>
        /// <param name="environment">The process environment.</param>
        /// <param name="isWindows">Whether Windows conventions apply.</param>
        public static string? ConfigurationDirectory(IEnvironmentReader environment, bool isWindows)
        {
            ArgumentNullException.ThrowIfNull(environment);
            return Below(isWindows ? Variable(environment, "APPDATA") : Xdg(environment, "XDG_CONFIG_HOME", ".config"));
        }

        /// <summary>Returns the per-user data folder (default workspaces), or <c>null</c> when it cannot be determined.</summary>
        /// <param name="environment">The process environment.</param>
        /// <param name="isWindows">Whether Windows conventions apply.</param>
        public static string? DataDirectory(IEnvironmentReader environment, bool isWindows)
        {
            ArgumentNullException.ThrowIfNull(environment);
            return Below(isWindows ? Variable(environment, "LOCALAPPDATA") : Xdg(environment, "XDG_DATA_HOME", Path.Combine(".local", "share")));
        }

        private static string? Xdg(IEnvironmentReader environment, string variable, string homeRelative)
        {
            if (Variable(environment, variable) is string xdg && Path.IsPathRooted(xdg))
            {
                return xdg;
            }

            return Variable(environment, "HOME") is string home ? Path.Combine(home, homeRelative) : null;
        }

        private static string? Variable(IEnvironmentReader environment, string name)
        {
            string? value = environment.GetVariable(name);
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string? Below(string? baseDirectory) => baseDirectory is null ? null : Path.Combine(baseDirectory, ApplicationFolderName);
    }
}
