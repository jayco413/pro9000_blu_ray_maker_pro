using System.Text.Json;

namespace BluRayMakerPro9000.Shell
{
    /// <summary>One recently opened project or plan.</summary>
    /// <param name="Kind"><c>project</c> or <c>plan</c>.</param>
    /// <param name="Value">The slug or the plan path.</param>
    internal sealed record RecentItem(string Kind, string Value);

    /// <summary>The recently opened projects and plans, kept in a small file in the user's application data.</summary>
    internal sealed class RecentItems
    {
        /// <summary>How many are kept.</summary>
        public const int Capacity = 10;

        private readonly string? _path;
        private List<RecentItem> _items;

        /// <summary>Initializes a new instance of the <see cref="RecentItems"/> class.</summary>
        /// <param name="path">The file, or null to keep them in memory only (tests).</param>
        public RecentItems(string? path)
        {
            _path = path;
            _items = [];
            if (path is not null && File.Exists(path))
            {
                try
                {
                    _items = JsonSerializer.Deserialize<List<RecentItem>>(File.ReadAllText(path)) ?? [];
                }
                catch (JsonException)
                {
                    _items = [];
                }
            }
        }

        /// <summary>Gets the items, newest first.</summary>
        public IReadOnlyList<RecentItem> Items => _items;

        /// <summary>Gets the default file location.</summary>
        public static string DefaultPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BluRayMakerPro9000", "recent.json");

        /// <summary>Moves an item to the front, adding it if new, and saves.</summary>
        public void Add(string kind, string value)
        {
            _items.RemoveAll(i => i.Kind == kind && string.Equals(i.Value, value, StringComparison.OrdinalIgnoreCase));
            _items.Insert(0, new RecentItem(kind, value));
            if (_items.Count > Capacity)
            {
                _items.RemoveRange(Capacity, _items.Count - Capacity);
            }

            if (_path is not null)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                    File.WriteAllText(_path, JsonSerializer.Serialize(_items));
                }
                catch (IOException)
                {
                    // Not being able to remember recent items is not worth interrupting anyone for.
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }
}
