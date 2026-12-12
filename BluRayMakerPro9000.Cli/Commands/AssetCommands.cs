using System.CommandLine;
using BluRayMakerPro9000.Cli.Infrastructure;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Cli.Commands
{
    /// <summary>
    /// <c>bdmaker asset add|list</c>: registers source files by path (metadata only; sources are never opened for write).
    /// </summary>
    public static class AssetCommands
    {
        /// <summary>Creates the <c>asset</c> command.</summary>
        public static Command Create(CliContext context, CommonOptions common)
        {
            Command asset = new("asset", "Register and list source assets.");
            asset.Subcommands.Add(CreateAdd(context, common));
            asset.Subcommands.Add(CreateList(context, common));
            return asset;
        }

        private static Command CreateAdd(CliContext context, CommonOptions common)
        {
            Option<string> projectOption = CommonOptions.Project();
            Option<string> pathOption = new("--path") { Description = "The source file.", Required = true };
            Option<string> kindOption = new("--kind") { Description = "Asset kind.", DefaultValueFactory = _ => "video" };
            kindOption.AcceptOnlyFromAmong([.. StudioEnumNames.Names<AssetKind>()]);
            Option<string?> nameOption = new("--name") { Description = "Display name (defaults to the file name)." };
            Option<string> rightsOption = new("--rights") { Description = "Rights status.", DefaultValueFactory = _ => "unknown" };
            rightsOption.AcceptOnlyFromAmong([.. StudioEnumNames.Names<RightsStatus>()]);
            Option<string?> notesOption = new("--notes") { Description = "Free-text notes." };
            Command command = new("add", "Register a source file (size and modification time are recorded; read-only roots are flagged).")
            {
                projectOption, pathOption, kindOption, nameOption, rightsOption, notesOption,
            };
            CliVerb.SetAction(command, context, common, writes: true, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                Asset asset = await projects.AddAssetAsync(
                    run.Require(projectOption),
                    StudioEnumNames.Parse<AssetKind>(run.Require(kindOption)),
                    run.Require(pathOption),
                    run.Get(nameOption),
                    StudioEnumNames.Parse<RightsStatus>(run.Require(rightsOption)),
                    run.Get(notesOption),
                    run.CancellationToken).ConfigureAwait(false);
                run.Output.Line($"Registered {StudioEnumNames.ToName(asset.AssetKind)} asset {asset.AssetId} \"{asset.DisplayName}\" "
                    + $"({asset.SizeBytes} bytes{(asset.IsReadOnlySource ? ", read-only source" : string.Empty)}).");
                run.Output.Json(new { ok = true, asset = CliViews.Asset(asset) });
                return ExitCodes.Success;
            }));
            return command;
        }

        private static Command CreateList(CliContext context, CommonOptions common)
        {
            Option<string> projectOption = CommonOptions.Project();
            Command command = new("list", "List a project's assets.") { projectOption };
            CliVerb.SetAction(command, context, common, writes: false, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                List<Asset> assets = await projects.ListAssetsAsync(run.Require(projectOption), run.CancellationToken).ConfigureAwait(false);
                foreach (Asset asset in assets)
                {
                    run.Output.Line($"{asset.AssetId}  {StudioEnumNames.ToName(asset.AssetKind),-10} {asset.DisplayName}  {asset.SourcePath}{(asset.IsReadOnlySource ? "  [read-only]" : string.Empty)}");
                }

                run.Output.Line($"{assets.Count} asset(s).");
                run.Output.Json(new { ok = true, assets = assets.Select(CliViews.Asset) });
                return ExitCodes.Success;
            }));
            return command;
        }
    }
}
