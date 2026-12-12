namespace BluRayMakerPro9000.Shell
{
    /// <summary>What the keyword bar's text points at.</summary>
    internal enum KeywordTargetKind
    {
        /// <summary>Nothing was typed.</summary>
        None,

        /// <summary>A built-in keyword such as <c>doctor</c>.</summary>
        Keyword,

        /// <summary>A disc plan file.</summary>
        Plan,

        /// <summary>Possibly a project slug (checked against the database by the caller).</summary>
        Project,
    }

    /// <summary>The parsed keyword bar.</summary>
    /// <param name="Kind">What it is.</param>
    /// <param name="Value">The keyword, plan path or slug.</param>
    internal sealed record KeywordTarget(KeywordTargetKind Kind, string Value);

    /// <summary>Turns what was typed in the keyword bar into a target. Pure, so it is unit tested.</summary>
    internal static class KeywordRouter
    {
        /// <summary>The plan file name looked for when a folder is typed.</summary>
        public const string PlanFileName = "disc-plan.json";

        /// <summary>The keywords and what they open, in the order Help lists them.</summary>
        public static readonly IReadOnlyList<(string Keyword, string Description)> Keywords =
        [
            ("welcome", "The start page"),
            ("projects", "List, create, import and export projects"),
            ("new", "Start a new project"),
            ("titles", "Titles of the current project"),
            ("chapters", "Chapters of the current project"),
            ("assets", "Media files of the current project"),
            ("menus", "Menu designer for the current project"),
            ("validate", "Check the current project"),
            ("open", "Open a disc plan"),
            ("preview", "Try the current disc plan with a remote control"),
            ("check", "Check the current disc plan for problems"),
            ("budget", "Will the current disc plan fit?"),
            ("build", "Build the disc from the current plan"),
            ("doctor", "Check settings, tools and the database"),
            ("cascade", "Cascade the windows"),
            ("tile", "Tile the windows side by side"),
            ("help", "Keywords and shortcuts"),
            ("about", "About Blu Ray Maker Pro 9000"),
        ];

        private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["home"] = "welcome",
            ["start"] = "welcome",
            ["project"] = "projects",
            ["remote"] = "preview",
            ["lint"] = "check",
            ["size"] = "budget",
            ["keywords"] = "help",
            ["?"] = "help",
        };

        /// <summary>Parses the keyword bar.</summary>
        /// <param name="text">What was typed.</param>
        /// <param name="fileExists">Checks a file.</param>
        /// <param name="directoryExists">Checks a folder.</param>
        public static KeywordTarget Parse(string? text, Func<string, bool> fileExists, Func<string, bool> directoryExists)
        {
            string value = (text ?? string.Empty).Trim().Trim('"');
            if (value.Length == 0)
            {
                return new KeywordTarget(KeywordTargetKind.None, string.Empty);
            }

            string keyword = Aliases.TryGetValue(value, out string? alias) ? alias : value.ToLowerInvariant();
            if (Keywords.Any(k => k.Keyword == keyword))
            {
                return new KeywordTarget(KeywordTargetKind.Keyword, keyword);
            }

            if (fileExists(value))
            {
                return new KeywordTarget(KeywordTargetKind.Plan, Path.GetFullPath(value));
            }

            if (directoryExists(value))
            {
                string candidate = Path.Combine(value, PlanFileName);
                string inBuild = Path.Combine(value, "build", PlanFileName);
                if (fileExists(candidate))
                {
                    return new KeywordTarget(KeywordTargetKind.Plan, Path.GetFullPath(candidate));
                }

                if (fileExists(inBuild))
                {
                    return new KeywordTarget(KeywordTargetKind.Plan, Path.GetFullPath(inBuild));
                }
            }

            return new KeywordTarget(KeywordTargetKind.Project, value);
        }
    }
}
