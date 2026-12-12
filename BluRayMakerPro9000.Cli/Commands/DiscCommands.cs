using System.CommandLine;
using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Cli.Infrastructure;

namespace BluRayMakerPro9000.Cli.Commands
{
    /// <summary>
    /// <c>bdmaker disc build</c>: writes the BDMV/CERTIFICATE folder from a disc plan (disc-plan.json),
    /// the tsMuxeR title clips and the rendered menus. <c>bdmaker disc inject-ig</c>: copies the title clips with the
    /// in-film menu IG stream added (ADR-0004). Neither uses the database.
    /// </summary>
    public static class DiscCommands
    {
        /// <summary>Creates the command group.</summary>
        public static Command Create(CliContext context, CommonOptions common)
        {
            Command disc = new("disc", "Build the disc folder from a disc plan.");
            disc.Subcommands.Add(CreateBuild(context, common));
            disc.Subcommands.Add(CreateInjectIg(context, common));
            return disc;
        }

        private static Command CreateInjectIg(CliContext context, CommonOptions common)
        {
            Option<string> planOption = new("--plan") { Description = "disc-plan.json with an inFilmMenu section.", Required = true };
            Option<string> clipsOption = new("--clips") { Description = "Folder with the original tsMuxeR outputs <clip>_bd/BDMV (read only).", Required = true };
            Option<string> outOption = new("--out") { Description = "Folder for the new clips <clip>_bd/BDMV (not the clips folder).", Required = true };
            Option<string> onlyOption = new("--only") { Description = "Comma-separated title or clip ids to process (default: all)." };
            Option<bool> noVerifyOption = new("--no-verify") { Description = "Skip re-reading each new clip against its original." };
            Command command = new("inject-ig", "Add the always-on in-film menu IG stream (ADR-0004) to copies of the title clips.")
            {
                planOption, clipsOption, outOption, onlyOption, noVerifyOption,
            };
            CliVerb.SetAction(command, context, common, writes: false, run =>
            {
                string planPath = Path.GetFullPath(run.Require(planOption));
                AuthoringPlan plan = AuthoringPlan.Parse(File.ReadAllText(planPath));
                string[]? only = run.Get(onlyOption)?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                InFilmMenuInjector injector = new();
                injector.InjectAll(plan, Path.GetDirectoryName(planPath)!, run.Require(clipsOption), run.Require(outOption), only, !run.Get(noVerifyOption));
                foreach (string line in injector.Report)
                {
                    run.Output.Line(line);
                }

                run.Output.Line($"inject-ig: {injector.Report.Count} clip(s) written to {run.Require(outOption)}");
                run.Output.Json(new { ok = true, clips = injector.Report.Count, report = injector.Report });
                return Task.FromResult(ExitCodes.Success);
            });
            return command;
        }

        private static Command CreateBuild(CliContext context, CommonOptions common)
        {
            Option<string> planOption = new("--plan") { Description = "The disc plan (disc-plan.json).", Required = true };
            Option<string> clipsOption = new("--clips") { Description = "Folder with the tsMuxeR outputs <clip>_bd/BDMV.", Required = true };
            Option<string> outOption = new("--out") { Description = "Disc root to write (BDMV and CERTIFICATE); replaced if it holds only a previous disc.", Required = true };
            Command command = new("build", "Write BDMV (with BACKUP) and CERTIFICATE from a disc plan.") { planOption, clipsOption, outOption };
            CliVerb.SetAction(command, context, common, writes: false, run =>
            {
                string planPath = Path.GetFullPath(run.Require(planOption));
                AuthoringPlan plan = AuthoringPlan.Parse(File.ReadAllText(planPath));
                DiscBuilder builder = new();
                builder.Build(plan, Path.GetDirectoryName(planPath)!, run.Require(clipsOption), run.Require(outOption));
                foreach (string line in builder.Report)
                {
                    run.Output.Line(line);
                }

                run.Output.Line($"disc build: {plan.Titles.Count} titles, {plan.Menus.Count} menus; volume label for the image: {plan.VolumeLabel}");
                run.Output.Json(new { ok = true, titles = plan.Titles.Count, menus = plan.Menus.Count, volumeLabel = plan.VolumeLabel, report = builder.Report });
                return Task.FromResult(ExitCodes.Success);
            });
            return command;
        }
    }
}
