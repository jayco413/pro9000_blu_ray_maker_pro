using System.Text.Json;
using BluRayMakerPro9000.Authoring.Production;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>A disc plan read from its file (read only: the plan windows never write a plan).</summary>
    /// <param name="FilePath">The full path of the plan file.</param>
    /// <param name="Directory">The folder the plan's relative paths are relative to.</param>
    /// <param name="Plan">The parsed plan.</param>
    internal sealed record PlanDocument(string FilePath, string Directory, AuthoringPlan Plan)
    {
        /// <summary>Reads a plan; returns null and a readable reason when it cannot be read.</summary>
        public static PlanDocument? TryLoad(string path, out string? error)
        {
            try
            {
                string full = Path.GetFullPath(path);
                AuthoringPlan plan = AuthoringPlan.Parse(File.ReadAllText(full));
                error = null;
                return new PlanDocument(full, Path.GetDirectoryName(full) ?? ".", plan);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or ArgumentException or NotSupportedException)
            {
                error = $"The plan {path} could not be read: {ex.Message}";
                return null;
            }
        }
    }
}
