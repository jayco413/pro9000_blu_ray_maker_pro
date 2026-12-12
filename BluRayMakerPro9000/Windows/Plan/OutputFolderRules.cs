using BluRayMakerPro9000.AppSupport.Safety;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>
    /// Decides whether the build window may write to an output folder: never under a read-only media root
    /// (<c>MediaRoots:ReadOnly</c>), and never on, inside or around a folder the build reads (the clips, the plan's
    /// folder), because the disc builder replaces its output folder.
    /// </summary>
    internal static class OutputFolderRules
    {
        /// <summary>Returns why <paramref name="output"/> may not be written, or null when it may.</summary>
        /// <param name="output">The output folder.</param>
        /// <param name="guard">The read-only roots of the studio settings, or null when the settings are not loaded.</param>
        /// <param name="sources">Folders the operation reads (null entries are ignored).</param>
        public static string? Check(string? output, ReadOnlyRootGuard? guard, params string?[] sources)
        {
            if (string.IsNullOrWhiteSpace(output))
            {
                return "Choose an output folder first.";
            }

            string full;
            try
            {
                full = Normalize(output);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return $"{output} is not a valid folder: {ex.Message}";
            }

            if (guard?.FindRoot(full) is string root)
            {
                return $"{full} is under the read-only media root {root}; source media are never written. Choose a workspace folder.";
            }

            foreach (string source in sources.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => Normalize(s!)))
            {
                if (IsSameOrInside(full, source))
                {
                    return $"{full} is the source folder {source} or inside it; the build never writes into what it reads.";
                }

                if (IsSameOrInside(source, full))
                {
                    return $"{full} contains the source folder {source}; the build replaces its output folder, so it may not hold its sources.";
                }
            }

            return null;
        }

        /// <summary>Returns whether a folder exists and holds anything.</summary>
        public static bool HasContent(string folder)
        {
            try
            {
                return Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return true;
            }
        }

        private static bool IsSameOrInside(string path, string folder)
        {
            return path.Equals(folder, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(folder.EndsWith(Path.DirectorySeparatorChar) ? folder : folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        private static string Normalize(string path)
        {
            string full = Path.GetFullPath(path.Trim().Replace('/', Path.DirectorySeparatorChar));
            string? root = Path.GetPathRoot(full);
            return full.Length > (root?.Length ?? 0) ? full.TrimEnd(Path.DirectorySeparatorChar) : full;
        }
    }
}
