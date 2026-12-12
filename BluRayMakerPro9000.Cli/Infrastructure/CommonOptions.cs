using System.CommandLine;

namespace BluRayMakerPro9000.Cli.Infrastructure
{
    /// <summary>
    /// Options shared by every verb.
    /// </summary>
    public sealed class CommonOptions
    {
        /// <summary>Gets <c>--json</c>: print one machine-readable JSON document.</summary>
        public Option<bool> Json { get; } = new("--json")
        {
            Description = "Print machine-readable JSON instead of text.",
            Recursive = true,
        };

        /// <summary>
        /// Gets <c>--confirm-database &lt;name&gt;</c>: required, with <c>DOTNET_ENVIRONMENT=Production</c>, before a
        /// write-capable verb touches the production database.
        /// </summary>
        public Option<string?> ConfirmDatabase { get; } = new("--confirm-database")
        {
            Description = "Name of the production database, confirming an authorized production write.",
            Recursive = true,
        };

        /// <summary>Creates <c>--project/-p &lt;slug&gt;</c> (required).</summary>
        public static Option<string> Project() => new("--project", "-p")
        {
            Description = "The project slug, for example sample-disc.",
            Required = true,
        };
    }
}
