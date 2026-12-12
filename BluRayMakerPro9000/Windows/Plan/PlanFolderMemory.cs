using System.Text.Json;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>
    /// Remembers <see cref="PlanFolders"/> per plan in a small file in the user's application data, so the budget and
    /// build windows do not ask again. A missing or unreadable file just means nothing is remembered.
    /// </summary>
    internal sealed class PlanFolderMemory
    {
        private readonly string? _path;
        private readonly Dictionary<string, PlanFolders> _byPlan;

        /// <summary>Initializes a new instance of the <see cref="PlanFolderMemory"/> class.</summary>
        /// <param name="path">The file, or null to remember in memory only (tests).</param>
        public PlanFolderMemory(string? path)
        {
            _path = path;
            _byPlan = new Dictionary<string, PlanFolders>(StringComparer.OrdinalIgnoreCase);
            if (path is null || !File.Exists(path))
            {
                return;
            }

            try
            {
                Dictionary<string, PlanFolders>? saved = JsonSerializer.Deserialize<Dictionary<string, PlanFolders>>(File.ReadAllText(path));
                foreach ((string plan, PlanFolders folders) in saved ?? [])
                {
                    _byPlan[plan] = folders;
                }
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                _byPlan.Clear();
            }
        }

        /// <summary>Gets the default file location.</summary>
        public static string DefaultPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BluRayMakerPro9000", "plan-folders.json");

        /// <summary>Returns the folders remembered for a plan (all null when none).</summary>
        public PlanFolders Get(string planPath) => _byPlan.TryGetValue(planPath, out PlanFolders? folders) ? folders : new PlanFolders();

        /// <summary>Changes the folders remembered for a plan and saves.</summary>
        public void Update(string planPath, Func<PlanFolders, PlanFolders> change)
        {
            ArgumentNullException.ThrowIfNull(change);
            _byPlan[planPath] = change(Get(planPath));
            if (_path is null)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.WriteAllText(_path, JsonSerializer.Serialize(_byPlan));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Not being able to remember a folder is not worth interrupting anyone for.
            }
        }
    }
}
