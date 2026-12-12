using System.CommandLine;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.Cli.Infrastructure;

namespace BluRayMakerPro9000.Cli.Commands
{
    /// <summary>
    /// <c>bdmaker doctor</c>: checks tools, WSL, the database, read-only roots and workspaces. Read-only.
    /// </summary>
    public static class DoctorCommand
    {
        /// <summary>Creates the command.</summary>
        public static Command Create(CliContext context, CommonOptions common)
        {
            Command command = new("doctor", "Check tools, WSL, the database, read-only media roots and workspaces.");
            CliVerb.SetAction(command, context, common, writes: false, async run =>
            {
                run.Output.Line($"bdmaker doctor ({run.Runtime.Settings.EnvironmentName}; actor {run.Runtime.Actor})");
                DoctorReport report = await run.Runtime.CreateDoctor(run.Context.Tools, run.Context.Files).RunAsync(run.CancellationToken).ConfigureAwait(false);
                int exitCode = ExitCodeOf(report);
                foreach (DoctorCheck check in report.Checks)
                {
                    string mark = check.Status switch { DoctorStatus.Ok => "ok  ", DoctorStatus.Warning => "warn", _ => "FAIL" };
                    run.Output.Line($"  [{mark}] {check.Name}: {check.Detail}");
                }

                run.Output.Line(exitCode == ExitCodes.Success ? "doctor: all required checks passed." : $"doctor: failed (exit {exitCode}).");
                run.Output.Json(new
                {
                    ok = exitCode == ExitCodes.Success,
                    exitCode,
                    environment = run.Runtime.Settings.EnvironmentName,
                    actor = run.Runtime.Actor.Value,
                    checks = report.Checks.Select(check => new
                    {
                        name = check.Name,
                        category = check.Category.ToString().ToLowerInvariant(),
                        status = check.Status.ToString().ToLowerInvariant(),
                        detail = check.Detail,
                    }),
                });
                return exitCode;
            });
            return command;
        }

        /// <summary>A database failure exits 4; any other failure exits 3; warnings alone pass.</summary>
        public static int ExitCodeOf(DoctorReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            return report.HasDatabaseFailure ? ExitCodes.DatabaseError
                : report.HasEnvironmentFailure ? ExitCodes.EnvironmentMissing
                : ExitCodes.Success;
        }
    }
}
