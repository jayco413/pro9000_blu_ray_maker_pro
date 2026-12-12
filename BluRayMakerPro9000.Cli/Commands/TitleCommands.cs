using System.CommandLine;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Cli.Infrastructure;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Cli.Commands
{
    /// <summary>
    /// <c>bdmaker title add|list</c>.
    /// </summary>
    public static class TitleCommands
    {
        /// <summary>Creates the <c>title</c> command.</summary>
        public static Command Create(CliContext context, CommonOptions common)
        {
            Command title = new("title", "Add and list titles.");
            title.Subcommands.Add(CreateAdd(context, common));
            title.Subcommands.Add(CreateList(context, common));
            return title;
        }

        private static Command CreateAdd(CliContext context, CommonOptions common)
        {
            Option<string> projectOption = CommonOptions.Project();
            Option<string> nameOption = new("--name") { Description = "Display name.", Required = true };
            Option<string> kindOption = new("--kind") { Description = "Title kind.", DefaultValueFactory = _ => "feature" };
            kindOption.AcceptOnlyFromAmong([.. StudioEnumNames.Names<TitleKind>()]);
            Option<string?> numberOption = new("--number") { Description = "Production number, for example 01." };
            Option<int?> yearOption = new("--year") { Description = "Release year." };
            Option<int?> orderOption = new("--order") { Description = "Sort order (default: after the last title)." };
            Option<string?> assetOption = new("--asset") { Description = "Source asset (id, path or name) for the first segment." };
            Option<string?> startOption = new("--start") { Description = "Source start, [[hh:]mm:]ss[.fff] (default 0)." };
            Option<string?> endOption = new("--end") { Description = "Source end (exclusive), [[hh:]mm:]ss[.fff]." };
            Command command = new("add", "Add a title, optionally with its first source segment.")
            {
                projectOption, nameOption, kindOption, numberOption, yearOption, orderOption, assetOption, startOption, endOption,
            };
            command.Validators.Add(result =>
            {
                if (result.GetValue(assetOption) is null && (result.GetValue(startOption) is not null || result.GetValue(endOption) is not null))
                {
                    result.AddError("--start and --end describe a segment and need --asset.");
                }
            });
            CliVerb.SetAction(command, context, common, writes: true, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                TitleSummary summary = await projects.AddTitleAsync(
                    run.Require(projectOption),
                    new NewTitleRequest
                    {
                        DisplayName = run.Require(nameOption),
                        TitleKind = StudioEnumNames.Parse<TitleKind>(run.Require(kindOption)),
                        ProductionNumber = run.Get(numberOption),
                        ReleaseYear = run.Get(yearOption),
                        SortOrder = run.Get(orderOption),
                        Asset = run.Get(assetOption),
                        SourceStart = ParseTimecode(run.Get(startOption)),
                        SourceEnd = ParseTimecode(run.Get(endOption)),
                    },
                    run.CancellationToken).ConfigureAwait(false);
                run.Output.Line($"Added title {summary.Title.TitleId} \"{summary.Title.DisplayName}\" (order {summary.Title.SortOrder}, "
                    + $"{summary.SegmentCount} segment(s), duration {summary.Duration?.ToString() ?? "unknown"}).");
                run.Output.Json(new { ok = true, title = CliViews.Title(summary) });
                return ExitCodes.Success;
            }));
            return command;
        }

        private static Command CreateList(CliContext context, CommonOptions common)
        {
            Option<string> projectOption = CommonOptions.Project();
            Command command = new("list", "List a project's titles.") { projectOption };
            CliVerb.SetAction(command, context, common, writes: false, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                IReadOnlyList<TitleSummary> titles = await projects.ListTitlesAsync(run.Require(projectOption), run.CancellationToken).ConfigureAwait(false);
                foreach (TitleSummary summary in titles)
                {
                    run.Output.Line($"{summary.Title.SortOrder,3}. {summary.Title.ProductionNumber,-4} {summary.Title.DisplayName,-40} "
                        + $"{StudioEnumNames.ToName(summary.Title.TitleKind),-14} {summary.Duration?.ToString() ?? "--:--:--.---"}  {summary.ChapterCount} ch  {summary.Title.TitleId}");
                }

                run.Output.Line($"{titles.Count} title(s).");
                run.Output.Json(new { ok = true, titles = titles.Select(CliViews.Title) });
                return ExitCodes.Success;
            }));
            return command;
        }

        /// <summary>Parses an optional timecode (a malformed one is a usage error).</summary>
        internal static Timecode? ParseTimecode(string? text)
        {
            return text is null ? null : Timecode.Parse(text);
        }
    }
}
