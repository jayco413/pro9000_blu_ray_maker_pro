using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using BluRayMakerPro9000.Windows.Plan;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>The build window: folder rules, confirmation and the background run.</summary>
    public sealed class PlanBuildTests
    {
        private static PlanTestFiles WithoutInFilmMenu() => new(p => p with { InFilmMenu = null });

        [AvaloniaFact]
        public void TheClipsFolderNextToThePlanIsShownAndTheMissingSettingsAreExplained()
        {
            using PlanTestFiles files = new();
            string clips = files.CreateClips("clips", 1000);
            PlanFolderMemory memory = new(null);
            PlanBuildView view = new(new PlanTestShell(), files.PlanPath, memory);
            Window window = PlanTestUi.Host(view);

            Assert.Equal(clips, memory.Get(files.PlanPath).ClipsFolder);
            Assert.Equal(clips, PlanTestUi.Find<TextBlock>(view, "BuildClipsPath").Text);
            Assert.Equal("(not chosen)", PlanTestUi.Find<TextBlock>(view, "BuildDiscPath").Text);
            Assert.True(PlanTestUi.Find<TextBlock>(view, "BuildGuardNote").IsVisible);
            Assert.False(PlanTestUi.Find<Button>(view, "BuildCancel").IsEnabled);
            window.Close();
        }

        [AvaloniaFact]
        public async Task TheDiscFolderMayNotBeInsideTheClips()
        {
            using PlanTestFiles files = WithoutInFilmMenu();
            string clips = files.CreateClips("clips", 1000);
            PlanFolderMemory memory = new(null);
            memory.Update(files.PlanPath, f => f with { ClipsFolder = clips, DiscFolder = Path.Combine(clips, "film_bd") });
            PlanBuildView view = new(new PlanTestShell(), files.PlanPath, memory);
            Window window = PlanTestUi.Host(view);

            await view.BuildAsync();

            Assert.Contains("is the source folder", view.Message, StringComparison.Ordinal);
            Assert.Empty(view.Log);
            Assert.True(Directory.Exists(Path.Combine(clips, "film_bd", "BDMV", "STREAM")));
            window.Close();
        }

        [AvaloniaFact]
        public async Task APlanWithAnInFilmMenuIsBuiltFromTheInjectedClips()
        {
            using PlanTestFiles files = new();
            PlanFolderMemory memory = new(null);
            memory.Update(files.PlanPath, f => f with { ClipsFolder = files.CreateClips("clips", 1000), DiscFolder = Path.Combine(files.Root, "disc") });
            PlanBuildView view = new(new PlanTestShell(), files.PlanPath, memory);
            Window window = PlanTestUi.Host(view);

            await view.BuildAsync();

            Assert.StartsWith("The plan has an in-film menu: inject it first", view.Message, StringComparison.Ordinal);
            window.Close();
        }

        [AvaloniaFact]
        public async Task ANonEmptyDiscFolderIsKeptWhenTheUserSaysNo()
        {
            using PlanTestFiles files = WithoutInFilmMenu();
            string disc = Path.Combine(files.Root, "disc");
            Directory.CreateDirectory(disc);
            File.WriteAllText(Path.Combine(disc, "keep.txt"), "mine");
            PlanFolderMemory memory = new(null);
            memory.Update(files.PlanPath, f => f with { ClipsFolder = files.CreateClips("clips", 1000), DiscFolder = disc });
            PlanTestShell shell = new();
            shell.Answers.Enqueue(false);
            PlanBuildView view = new(shell, files.PlanPath, memory);
            Window window = PlanTestUi.Host(view);

            await view.BuildAsync();

            Assert.Single(shell.Questions);
            Assert.StartsWith("Replace the disc folder?", shell.Questions[0], StringComparison.Ordinal);
            Assert.StartsWith("Build cancelled", view.Message, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(disc, "keep.txt")));
            window.Close();
        }

        [AvaloniaFact]
        public async Task TheBuildRunsInTheBackgroundAndAFailureIsShownNotThrown()
        {
            using PlanTestFiles files = WithoutInFilmMenu();
            string disc = Path.Combine(files.Root, "disc");
            PlanFolderMemory memory = new(null);
            memory.Update(files.PlanPath, f => f with { ClipsFolder = files.CreateClips("clips", 1000, 1000), DiscFolder = disc });
            PlanTestShell shell = new();
            PlanBuildView view = new(shell, files.PlanPath, memory);
            Window window = PlanTestUi.Host(view);

            Task build = view.BuildAsync();
            Assert.True(view.IsRunning);
            Assert.False(PlanTestUi.Find<Button>(view, "BuildRun").IsEnabled);
            Assert.True(await PlanTestUi.WaitAsync(() => build.IsCompleted));
            await build;

            Assert.False(view.IsRunning);
            Assert.True(PlanTestUi.Find<Button>(view, "BuildRun").IsEnabled);
            Assert.StartsWith("Build failed: ", view.Message, StringComparison.Ordinal);
            Assert.Contains("00000.clpi", view.Message, StringComparison.Ordinal);
            Assert.StartsWith("Error: ", view.Log[^1], StringComparison.Ordinal);
            Assert.Empty(shell.Questions);
            window.Close();
        }

        [AvaloniaFact]
        public async Task InjectionNeedsAnInFilmMenuAndAnOutputOtherThanTheClips()
        {
            using (PlanTestFiles plain = WithoutInFilmMenu())
            {
                PlanBuildView view = new(new PlanTestShell(), plain.PlanPath, new PlanFolderMemory(null));
                Window window = PlanTestUi.Host(view);
                await view.InjectAsync();
                Assert.StartsWith("The plan has no in-film menu", view.Message, StringComparison.Ordinal);
                window.Close();
            }

            using PlanTestFiles files = new();
            string clips = files.CreateClips("clips", 1000);
            PlanFolderMemory memory = new(null);
            memory.Update(files.PlanPath, f => f with { ClipsFolder = clips, InFilmClipsFolder = clips });
            PlanBuildView same = new(new PlanTestShell(), files.PlanPath, memory);
            Window sameWindow = PlanTestUi.Host(same);

            await same.InjectAsync();

            Assert.Contains("is the source folder", same.Message, StringComparison.Ordinal);
            sameWindow.Close();
        }

        [AvaloniaFact]
        public async Task AFailedInjectionIsShownAndTheButtonsComeBack()
        {
            using PlanTestFiles files = new();
            PlanFolderMemory memory = new(null);
            memory.Update(files.PlanPath, f => f with { ClipsFolder = files.CreateClips("clips", 1000), InFilmClipsFolder = Path.Combine(files.Root, "clips-ig") });
            PlanBuildView view = new(new PlanTestShell(), files.PlanPath, memory);
            Window window = PlanTestUi.Host(view);

            await view.InjectAsync();

            Assert.StartsWith("Injection failed: ", view.Message, StringComparison.Ordinal);
            Assert.False(view.IsRunning);
            Assert.True(PlanTestUi.Find<Button>(view, "BuildInject").IsEnabled);
            Assert.False(PlanTestUi.Find<Button>(view, "BuildCancel").IsEnabled);
            window.Close();
        }
    }
}
