using System.CommandLine;
using BluRayMakerPro9000.Cli.Commands;
using BluRayMakerPro9000.Cli.Infrastructure;

namespace BluRayMakerPro9000.Cli
{
    /// <summary>
    /// Builds the <c>bdmaker</c> command tree and runs one command line.
    /// </summary>
    public static class CliApplication
    {
        /// <summary>Builds the root command.</summary>
        public static RootCommand Build(CliContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            CommonOptions common = new();
            RootCommand root = new("bdmaker: Blu Ray Maker Pro 9000 command line. The environment comes from DOTNET_ENVIRONMENT, or BDMAKER_ENVIRONMENT when that is not set.");
            root.Options.Add(common.Json);
            root.Options.Add(common.ConfirmDatabase);
            root.Subcommands.Add(DoctorCommand.Create(context, common));
            root.Subcommands.Add(DbCommands.Create(context, common));
            root.Subcommands.Add(ProjectCommands.Create(context, common));
            root.Subcommands.Add(ProjectCommands.CreateValidate(context, common, "validate"));
            root.Subcommands.Add(AssetCommands.Create(context, common));
            root.Subcommands.Add(TitleCommands.Create(context, common));
            root.Subcommands.Add(ChapterCommands.Create(context, common));
            root.Subcommands.Add(DiscCommands.Create(context, common));
            return root;
        }

        /// <summary>
        /// Parses and runs <paramref name="args"/>. A command line that does not parse exits
        /// <see cref="ExitCodes.UsageError"/> without loading settings or touching the database.
        /// </summary>
        public static async Task<int> RunAsync(CliContext context, string[] args, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(context);
            ParseResult result = Build(context).Parse(args);
            if (result.Errors.Count > 0)
            {
                foreach (System.CommandLine.Parsing.ParseError error in result.Errors)
                {
                    await context.Error.WriteLineAsync($"bdmaker: usage: {error.Message}").ConfigureAwait(false);
                }

                await context.Error.WriteLineAsync("Run 'bdmaker --help' (or '<verb> --help') for usage.").ConfigureAwait(false);
                return ExitCodes.UsageError;
            }

            return await result.InvokeAsync(new InvocationConfiguration { Output = context.Out, Error = context.Error }, cancellationToken).ConfigureAwait(false);
        }
    }
}
