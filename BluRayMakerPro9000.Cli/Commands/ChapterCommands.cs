using System.CommandLine;
using BluRayMakerPro9000.Cli.Infrastructure;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Domain.Values;

namespace BluRayMakerPro9000.Cli.Commands
{
    /// <summary>
    /// <c>bdmaker chapter add|list</c>: chapters are checked against the title's chapters and duration before storing.
    /// </summary>
    public static class ChapterCommands
    {
        /// <summary>Creates the <c>chapter</c> command.</summary>
        public static Command Create(CliContext context, CommonOptions common)
        {
            Command chapter = new("chapter", "Add and list chapters.");
            chapter.Subcommands.Add(CreateAdd(context, common));
            chapter.Subcommands.Add(CreateList(context, common));
            return chapter;
        }

        private static Option<string> TitleOption() => new("--title", "-t")
        {
            Description = "The title (id, production number or display name).",
            Required = true,
        };

        private static Command CreateAdd(CliContext context, CommonOptions common)
        {
            Option<string> projectOption = CommonOptions.Project();
            Option<string> titleOption = TitleOption();
            Option<string> nameOption = new("--name") { Description = "Chapter name.", Required = true };
            Option<string> startOption = new("--start") { Description = "Start in the title's program time, [[hh:]mm:]ss[.fff].", Required = true };
            Option<int?> numberOption = new("--number") { Description = "Chapter number (default: next)." };
            Option<string?> thumbnailOption = new("--thumbnail") { Description = "Thumbnail frame time (default: the start)." };
            Command command = new("add", "Add a chapter (refused if it breaks numbering, order or the title's duration).")
            {
                projectOption, titleOption, nameOption, startOption, numberOption, thumbnailOption,
            };
            CliVerb.SetAction(command, context, common, writes: true, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                (Chapter chapter, IReadOnlyList<ValidationIssue> warnings) = await projects.AddChapterAsync(
                    run.Require(projectOption),
                    run.Require(titleOption),
                    run.Require(nameOption),
                    Timecode.Parse(run.Require(startOption)),
                    run.Get(numberOption),
                    TitleCommands.ParseTimecode(run.Get(thumbnailOption)),
                    run.CancellationToken).ConfigureAwait(false);
                foreach (ValidationIssue warning in warnings)
                {
                    run.Output.Warning($"{warning.Path}: {warning.Message}");
                }

                run.Output.Line($"Added chapter {chapter.ChapterNumber} \"{chapter.ChapterName}\" at {chapter.Start} ({chapter.ChapterId}).");
                run.Output.Json(new { ok = true, chapter = CliViews.Chapter(chapter), warnings = warnings.Select(CliViews.Issue) });
                return ExitCodes.Success;
            }));
            return command;
        }

        private static Command CreateList(CliContext context, CommonOptions common)
        {
            Option<string> projectOption = CommonOptions.Project();
            Option<string> titleOption = TitleOption();
            Command command = new("list", "List a title's chapters.") { projectOption, titleOption };
            CliVerb.SetAction(command, context, common, writes: false, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                (Title title, IReadOnlyList<Chapter> chapters) = await projects.ListChaptersAsync(run.Require(projectOption), run.Require(titleOption), run.CancellationToken)
                    .ConfigureAwait(false);
                run.Output.Line($"{title.DisplayName}:");
                foreach (Chapter chapter in chapters)
                {
                    run.Output.Line($"  {chapter.ChapterNumber,3}  {chapter.Start}  {chapter.ChapterName}");
                }

                run.Output.Line($"{chapters.Count} chapter(s).");
                run.Output.Json(new { ok = true, titleId = title.TitleId, title = title.DisplayName, chapters = chapters.Select(CliViews.Chapter) });
                return ExitCodes.Success;
            }));
            return command;
        }
    }
}
