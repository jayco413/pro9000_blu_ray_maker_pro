using System.CommandLine;
using BluRayMakerPro9000.Cli.Infrastructure;
using BluRayMakerPro9000.Data.Postgres.Deployment;

namespace BluRayMakerPro9000.Cli.Commands
{
    /// <summary>
    /// <c>bdmaker db deploy|status</c>: applies the schema partials and reports the schema state.
    /// </summary>
    public static class DbCommands
    {
        /// <summary>Creates the <c>db</c> command.</summary>
        public static Command Create(CliContext context, CommonOptions common)
        {
            Command db = new("db", "Deploy and inspect the studio database schema.");
            db.Subcommands.Add(CreateDeploy(context, common));
            db.Subcommands.Add(CreateStatus(context, common));
            return db;
        }

        private static Command CreateDeploy(CliContext context, CommonOptions common)
        {
            Command command = new("deploy", "Apply pending schema partials (database/bluraystudio/postgresql) to the configured database.");
            CliVerb.SetAction(command, context, common, writes: true, async run =>
            {
                run.Output.Line($"Deploying schema to {run.Runtime.DatabaseDescription} as actor {run.Runtime.Actor} ...");
                StudioSchemaDeploymentResult result;
                try
                {
                    result = await new StudioSchemaDeployer().DeployAsync(
                        new StudioSchemaDeployment
                        {
                            ConnectionString = run.Runtime.BuildConnectionString(),
                            SchemaName = run.Runtime.Settings.Database.Schema,
                            EditorRole = run.Runtime.Settings.Database.EditorRole,
                        },
                        run.CancellationToken).ConfigureAwait(false);
                }
                catch (InvalidOperationException exception)
                {
                    string message = exception.InnerException is null ? exception.Message : $"{exception.Message} {exception.InnerException.Message}";
                    run.Output.Failure(ExitCodes.DatabaseError, message);
                    return ExitCodes.DatabaseError;
                }

                run.Output.Line(result.CreatedSchema ? $"Created schema '{result.SchemaName}'." : $"Schema '{result.SchemaName}' already existed.");
                run.Output.Line(result.AppliedPartials.Count == 0 ? "No pending partials." : $"Applied: {string.Join(", ", result.AppliedPartials)}");
                if (result.SkippedPartials.Count > 0)
                {
                    run.Output.Line($"Already applied: {string.Join(", ", result.SkippedPartials)}");
                }

                run.Output.Json(new
                {
                    ok = true,
                    target = run.Runtime.DatabaseDescription,
                    schema = result.SchemaName,
                    createdSchema = result.CreatedSchema,
                    appliedPartials = result.AppliedPartials,
                    skippedPartials = result.SkippedPartials,
                });
                return ExitCodes.Success;
            });
            return command;
        }

        private static Command CreateStatus(CliContext context, CommonOptions common)
        {
            Command command = new("status", "Show the server, schema, applied and pending partials (read-only).");
            CliVerb.SetAction(command, context, common, writes: false, async run =>
            {
                StudioSchemaStatus status = await run.Runtime.ReadSchemaStatusAsync(run.CancellationToken).ConfigureAwait(false);
                run.Output.Line($"Target:   {run.Runtime.DatabaseDescription}");
                run.Output.Line($"Server:   {status.ServerVersion}");
                run.Output.Line($"Login:    {status.CurrentUser} (TLS {(status.IsTls ? "on" : "off")})");
                run.Output.Line($"Schema:   {status.SchemaName} {(status.SchemaExists ? "exists" : "missing")}");
                run.Output.Line($"Applied:  {Join(status.AppliedPartials)}");
                run.Output.Line($"Pending:  {Join(status.PendingPartials)}");
                run.Output.Line($"Edited:   {Join(status.EditedPartials)}");
                run.Output.Line($"Tables:   {status.Tables.Count} ({Join(status.Tables)})");
                run.Output.Line($"Projects: {(status.ProjectCount?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "n/a")}");
                run.Output.Line(status.IsCurrent ? "Status:   current" : "Status:   NOT current (bdmaker db deploy)");
                run.Output.Json(new
                {
                    ok = status.IsCurrent,
                    target = run.Runtime.DatabaseDescription,
                    serverVersion = status.ServerVersion,
                    currentUser = status.CurrentUser,
                    isTls = status.IsTls,
                    schema = status.SchemaName,
                    schemaExists = status.SchemaExists,
                    appliedPartials = status.AppliedPartials,
                    pendingPartials = status.PendingPartials,
                    editedPartials = status.EditedPartials,
                    tables = status.Tables,
                    projectCount = status.ProjectCount,
                    isCurrent = status.IsCurrent,
                });
                return status.EditedPartials.Count > 0 ? ExitCodes.DatabaseError : ExitCodes.Success;
            });
            return command;
        }

        private static string Join(IReadOnlyList<string> items) => items.Count == 0 ? "-" : string.Join(", ", items);
    }
}
