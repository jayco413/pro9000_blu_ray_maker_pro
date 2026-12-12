using System.CommandLine;
using BluRayMakerPro9000.AppSupport;
using BluRayMakerPro9000.AppSupport.Configuration;
using BluRayMakerPro9000.AppSupport.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BluRayMakerPro9000.Cli.Infrastructure
{
    /// <summary>
    /// The plumbing every verb shares: output format, error mapping, settings, the production guard and the project
    /// service.
    /// </summary>
    public static class CliVerb
    {
        /// <summary>
        /// Attaches an action that loads settings and runs <paramref name="body"/> with errors mapped to exit codes.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="context">The process context.</param>
        /// <param name="common">The shared options.</param>
        /// <param name="writes">Whether the verb can write the database (applies <see cref="WriteGuard"/> first).</param>
        /// <param name="body">The verb.</param>
        public static void SetAction(
            Command command,
            CliContext context,
            CommonOptions common,
            bool writes,
            Func<VerbRun, Task<int>> body)
        {
            ArgumentNullException.ThrowIfNull(command);
            command.SetAction((ParseResult result, CancellationToken cancellationToken) =>
            {
                CliOutput output = new(context, result.GetValue(common.Json));
                return CliErrorHandler.RunAsync(output, async () =>
                {
                    StudioSettings settings = context.LoadSettings();
                    if (writes && WriteGuard.Refuse(output, settings, result.GetValue(common.ConfirmDatabase)) is int refused)
                    {
                        return refused;
                    }

                    return await body(new VerbRun(result, output, context, context.CreateRuntime(settings), cancellationToken)).ConfigureAwait(false);
                });
            });
        }

        /// <summary>Runs <paramref name="body"/> with the project service over a fresh connection.</summary>
        public static async Task<int> WithProjectsAsync(VerbRun run, Func<StudioProjectService, Task<int>> body)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(body);
            await using ServiceProvider services = run.Runtime.CreateDatabaseServices(run.Context.Files);
            return await body(services.GetRequiredService<StudioProjectService>()).ConfigureAwait(false);
        }
    }
}
