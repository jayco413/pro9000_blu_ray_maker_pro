using System.CommandLine;
using System.Globalization;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Cli.Infrastructure;
using BluRayMakerPro9000.Data.Postgres.Export;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;

namespace BluRayMakerPro9000.Cli.Commands
{
    /// <summary>
    /// <c>bdmaker project create|list|show|validate|export|import</c>.
    /// </summary>
    public static class ProjectCommands
    {
        /// <summary>Creates the <c>project</c> command.</summary>
        public static Command Create(CliContext context, CommonOptions common)
        {
            Command project = new("project", "Create, list, show, validate, export and import projects.");
            project.Subcommands.Add(CreateCreate(context, common));
            project.Subcommands.Add(CreateList(context, common));
            project.Subcommands.Add(CreateShow(context, common));
            project.Subcommands.Add(CreateValidate(context, common, "validate"));
            project.Subcommands.Add(CreateExport(context, common));
            project.Subcommands.Add(CreateImport(context, common));
            return project;
        }

        /// <summary>Creates a validate command (also registered at the top level as <c>bdmaker validate</c>).</summary>
        public static Command CreateValidate(CliContext context, CommonOptions common, string name)
        {
            Option<string> projectOption = CommonOptions.Project();
            Command command = new(name, "Validate a project (chapters, tracks, segments, menus, navigation); exit 1 on errors.") { projectOption };
            CliVerb.SetAction(command, context, common, writes: false, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                string slug = run.Require(projectOption);
                ValidationReport report = await projects.ValidateAsync(slug, run.CancellationToken).ConfigureAwait(false);
                foreach (ValidationIssue issue in report.Issues)
                {
                    run.Output.Line(CliViews.IssueLine(issue));
                }

                run.Output.Line($"{slug}: {report.Errors.Count} error(s), {report.Warnings.Count} warning(s).");
                run.Output.Json(new { ok = report.IsValid, project = slug, errors = report.Errors.Count, warnings = report.Warnings.Count, issues = report.Issues.Select(CliViews.Issue) });
                return report.IsValid ? ExitCodes.Success : ExitCodes.ValidationFailed;
            }));
            return command;
        }

        private static Command CreateCreate(CliContext context, CommonOptions common)
        {
            Option<string> slugOption = new("--slug") { Description = "Lowercase slug: letters, digits and single hyphens.", Required = true };
            Option<string> titleOption = new("--title") { Description = "Display name.", Required = true };
            Option<string?> discTitleOption = new("--disc-title") { Description = "Disc title (defaults to the display name)." };
            Command command = new("create", "Create a project.") { slugOption, titleOption, discTitleOption };
            CliVerb.SetAction(command, context, common, writes: true, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                Project project = await projects.CreateProjectAsync(run.Require(slugOption), run.Require(titleOption), run.Get(discTitleOption), run.CancellationToken)
                    .ConfigureAwait(false);
                run.Output.Line($"Created project {project.Slug} ({project.ProjectId}) \"{project.DisplayName}\".");
                run.Output.Json(new { ok = true, project = CliViews.Project(project) });
                return ExitCodes.Success;
            }));
            return command;
        }

        private static Command CreateList(CliContext context, CommonOptions common)
        {
            Option<bool> allOption = new("--all") { Description = "Include archived projects." };
            Command command = new("list", "List projects.") { allOption };
            CliVerb.SetAction(command, context, common, writes: false, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                List<Project> list = await projects.ListProjectsAsync(run.Get(allOption), run.CancellationToken).ConfigureAwait(false);
                foreach (Project project in list)
                {
                    run.Output.Line($"{project.Slug,-24} {project.DisplayName}{(project.IsArchived ? " (archived)" : string.Empty)}");
                }

                run.Output.Line($"{list.Count} project(s).");
                run.Output.Json(new { ok = true, projects = list.Select(CliViews.Project) });
                return ExitCodes.Success;
            }));
            return command;
        }

        private static Command CreateShow(CliContext context, CommonOptions common)
        {
            Option<string> projectOption = CommonOptions.Project();
            Command command = new("show", "Show a project and what it contains.") { projectOption };
            CliVerb.SetAction(command, context, common, writes: false, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                ProjectSnapshot snapshot = await projects.GetSnapshotAsync(run.Require(projectOption), run.CancellationToken).ConfigureAwait(false);
                Project project = snapshot.Project;
                Dictionary<string, int> counts = new()
                {
                    ["assets"] = snapshot.Assets.Count,
                    ["encodeProfiles"] = snapshot.EncodeProfiles.Count,
                    ["titles"] = snapshot.Titles.Count,
                    ["segments"] = snapshot.Segments.Count,
                    ["chapters"] = snapshot.Chapters.Count,
                    ["audioTracks"] = snapshot.AudioTracks.Count,
                    ["subtitleTracks"] = snapshot.SubtitleTracks.Count,
                    ["menus"] = snapshot.Menus.Count,
                    ["menuPages"] = snapshot.MenuPages.Count,
                    ["menuElements"] = snapshot.MenuElements.Count,
                };
                run.Output.Line($"{project.Slug}: {project.DisplayName}");
                run.Output.Line($"  id {project.ProjectId}, disc title \"{project.DiscTitle}\", row version {project.RowVersion}");
                run.Output.Line($"  capacity {project.DiscCapacityBytes.ToString("N0", CultureInfo.InvariantCulture)} bytes, margin {project.SafetyMarginBytes.ToString("N0", CultureInfo.InvariantCulture)} bytes");
                if (project.Audit is { } audit)
                {
                    run.Output.Line($"  created by {audit.CreatedBy} {audit.CreatedDate:u}; modified by {audit.ModifiedBy} {audit.ModifiedDate:u}");
                }

                run.Output.Line("  " + string.Join(", ", counts.Select(pair => $"{pair.Key} {pair.Value}")));
                run.Output.Json(new { ok = true, project = CliViews.Project(project), counts });
                return ExitCodes.Success;
            }));
            return command;
        }

        private static Command CreateExport(CliContext context, CommonOptions common)
        {
            Option<string> projectOption = CommonOptions.Project();
            Option<string?> outOption = new("--out") { Description = "Export file (default projects/<slug>/project.json under the current directory)." };
            Command command = new("export", "Write the project's deterministic JSON export and provenance sidecar.") { projectOption, outOption };
            CliVerb.SetAction(command, context, common, writes: false, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                string slug = run.Require(projectOption);
                string path = run.Get(outOption) ?? Path.Combine("projects", slug, "project.json");
                ProjectExportResult result = await projects.ExportAsync(slug, path, run.CancellationToken).ConfigureAwait(false);
                run.Output.Line($"{(result.Changed ? "Wrote" : "Unchanged")} {result.Path} (sha256 {result.Sha256})");
                run.Output.Line($"Provenance {result.ProvenancePath}");
                run.Output.Json(new { ok = true, project = slug, path = result.Path, provenancePath = result.ProvenancePath, sha256 = result.Sha256, changed = result.Changed });
                return ExitCodes.Success;
            }));
            return command;
        }

        private static Command CreateImport(CliContext context, CommonOptions common)
        {
            Option<string> fileOption = new("--file", "-f") { Description = "Export file to import.", Required = true };
            Option<string?> slugOption = new("--slug") { Description = "Import under this slug instead of the file's." };
            Option<bool> newIdsOption = new("--new-ids") { Description = "Give every row a new id (to copy a project inside one database)." };
            Command command = new("import", "Import an export into a new or empty project.") { fileOption, slugOption, newIdsOption };
            CliVerb.SetAction(command, context, common, writes: true, run => CliVerb.WithProjectsAsync(run, async projects =>
            {
                ProjectImportResult result = await projects.ImportAsync(run.Require(fileOption), run.Get(slugOption), run.Get(newIdsOption), run.CancellationToken)
                    .ConfigureAwait(false);
                run.Output.Line($"Imported into {(result.CreatedProject ? "new" : "empty")} project {result.Slug} ({result.ProjectId}).");
                run.Output.Line("  " + string.Join(", ", result.RowCounts.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key} {pair.Value}")));
                run.Output.Json(new { ok = true, projectId = result.ProjectId, slug = result.Slug, createdProject = result.CreatedProject, rowCounts = result.RowCounts });
                return ExitCodes.Success;
            }));
            return command;
        }
    }
}
