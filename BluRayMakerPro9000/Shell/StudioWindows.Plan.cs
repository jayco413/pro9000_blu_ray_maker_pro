using Avalonia;
using BluRayMakerPro9000.Windows.Plan;
using JayCo413.AvaloniaMdi;

namespace BluRayMakerPro9000.Shell
{
    /// <summary>The disc plan windows.</summary>
    internal sealed partial class StudioWindows
    {
        private PlanFolderMemory? _planFolders;

        /// <summary>Gets or sets the folders remembered per plan (clips, built disc, outputs); created on first use.</summary>
        public PlanFolderMemory PlanFolders
        {
            get => _planFolders ??= new PlanFolderMemory(PlanFolderMemory.DefaultPath);
            set => _planFolders = value;
        }

        /// <summary>The remote-control preview of a plan.</summary>
        public MdiWindow PlanPreview(string planPath) =>
            Open($"preview:{planPath}", $"Preview: {PlanLabel(planPath)}", "preview", () => new PlanPreviewView(Shell, planPath), new Size(1020, 680));

        /// <summary>The plan check.</summary>
        public MdiWindow PlanCheck(string planPath) =>
            Open($"check:{planPath}", $"Check: {PlanLabel(planPath)}", "validate", () => new PlanCheckView(Shell, planPath), new Size(760, 480));

        /// <summary>The capacity budget.</summary>
        public MdiWindow Budget(string planPath) =>
            Open($"budget:{planPath}", $"Budget: {PlanLabel(planPath)}", "budget", () => new PlanBudgetView(Shell, planPath, PlanFolders), new Size(760, 520));

        /// <summary>The build runner.</summary>
        public MdiWindow Build(string planPath) =>
            Open($"build:{planPath}", $"Build: {PlanLabel(planPath)}", "build", () => new PlanBuildView(Shell, planPath, PlanFolders), new Size(820, 560));

        /// <summary>A short name for a plan: its folder (plans are usually all called disc-plan.json).</summary>
        public static string PlanLabel(string planPath)
        {
            string? folder = Path.GetDirectoryName(planPath);
            string name = Path.GetFileName(planPath);
            if (folder is null)
            {
                return name;
            }

            string parent = Path.GetFileName(folder);
            if (string.Equals(parent, "build", StringComparison.OrdinalIgnoreCase))
            {
                parent = Path.GetFileName(Path.GetDirectoryName(folder) ?? folder);
            }

            return string.Equals(name, KeywordRouter.PlanFileName, StringComparison.OrdinalIgnoreCase) ? parent : $"{parent}/{name}";
        }
    }
}
