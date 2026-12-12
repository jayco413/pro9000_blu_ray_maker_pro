namespace BluRayMakerPro9000.AppSupport.Safety
{
    /// <summary>
    /// Refuses writes under the configured read-only media roots (<c>MediaRoots:ReadOnly</c>;
    /// MEDIA_AND_SOURCE_GUIDELINES.md section 1). Comparison is by full path, case-insensitive, on whole path segments
    /// (<c>T:\Archive2</c> is not under <c>T:\Archive</c>).
    /// </summary>
    public sealed class ReadOnlyRootGuard
    {
        private readonly IReadOnlyList<string> _roots;

        /// <summary>Creates the guard for the given roots.</summary>
        public ReadOnlyRootGuard(IEnumerable<string> roots)
        {
            ArgumentNullException.ThrowIfNull(roots);
            _roots = [.. roots.Where(root => !string.IsNullOrWhiteSpace(root)).Select(Normalize).Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        /// <summary>Gets the normalised roots.</summary>
        public IReadOnlyList<string> Roots => _roots;

        /// <summary>Returns the read-only root containing <paramref name="path"/>, or <c>null</c>.</summary>
        public string? FindRoot(string path)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            string full = Normalize(path);
            return _roots.FirstOrDefault(root =>
                full.Equals(root, StringComparison.OrdinalIgnoreCase)
                || full.StartsWith(root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Returns whether <paramref name="path"/> is under a read-only root.</summary>
        public bool IsReadOnly(string path)
        {
            return FindRoot(path) is not null;
        }

        /// <summary>Throws unless <paramref name="path"/> may be written.</summary>
        /// <exception cref="ReadOnlySourceException">The path is under a read-only root.</exception>
        public void EnsureWritable(string path)
        {
            if (FindRoot(path) is string root)
            {
                throw new ReadOnlySourceException(
                    $"Refusing to write '{path}': it is under the read-only media root '{root}' (MediaRoots:ReadOnly). "
                    + "Write to the workspace instead.");
            }
        }

        private static string Normalize(string path)
        {
            string full = Path.GetFullPath(path.Trim().Replace('/', Path.DirectorySeparatorChar));
            string? root = Path.GetPathRoot(full);
            return full.Length > (root?.Length ?? 0) ? full.TrimEnd(Path.DirectorySeparatorChar) : full;
        }
    }
}
