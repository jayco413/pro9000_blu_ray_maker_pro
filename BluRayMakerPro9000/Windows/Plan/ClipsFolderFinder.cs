using BluRayMakerPro9000.Authoring.Production;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>
    /// Looks for the clips folder of a plan near the plan: a folder called <c>clips</c>, or any folder holding the
    /// first title's <c>&lt;clip&gt;_bd/BDMV</c>, in the plan's folder, its parent or its grandparent. Only lists
    /// directories; never opens or writes a file.
    /// </summary>
    internal static class ClipsFolderFinder
    {
        /// <summary>How many folder levels above the plan are searched.</summary>
        public const int LevelsUp = 2;

        /// <summary>Returns the clips folder found near the plan, or null.</summary>
        public static string? Find(AuthoringPlan plan, string planDirectory)
        {
            ArgumentNullException.ThrowIfNull(plan);
            string? firstClip = plan.Titles.Count > 0 ? plan.Titles[0].Clip + "_bd" : null;
            DirectoryInfo? level = new(planDirectory);
            List<string> holding = [];
            for (int i = 0; i <= LevelsUp && level is not null; i++, level = level.Parent)
            {
                string named = Path.Combine(level.FullName, "clips");
                if (Directory.Exists(named))
                {
                    return named;
                }

                if (firstClip is not null)
                {
                    holding.AddRange(Children(level).Where(child => Directory.Exists(Path.Combine(child, firstClip, "BDMV"))));
                }
            }

            return holding.FirstOrDefault();
        }

        private static IEnumerable<string> Children(DirectoryInfo directory)
        {
            try
            {
                return directory.Exists ? directory.EnumerateDirectories().Select(d => d.FullName).Order(StringComparer.OrdinalIgnoreCase).ToList() : [];
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }
    }
}
