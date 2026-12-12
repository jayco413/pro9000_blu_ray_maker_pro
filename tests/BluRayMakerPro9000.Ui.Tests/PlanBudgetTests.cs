using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using BluRayMakerPro9000.AppSupport.Budget;
using BluRayMakerPro9000.Windows;
using BluRayMakerPro9000.Windows.Plan;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>The capacity budget window.</summary>
    public sealed class PlanBudgetTests
    {
        private const long Bd25 = 25_025_314_816;

        [AvaloniaFact]
        public async Task TheClipsFolderNextToThePlanIsFoundMeasuredAndRemembered()
        {
            using PlanTestFiles files = new();
            string clips = files.CreateClips("clips", 1_000_000, 500_000);
            PlanTestShell shell = new();
            PlanFolderMemory memory = new(null);
            PlanBudgetView view = new(shell, files.PlanPath, memory);
            Window window = PlanTestUi.Host(view);
            await view.RefreshAsync();

            Assert.Empty(shell.FolderPrompts);
            Assert.Equal(clips, memory.Get(files.PlanPath).ClipsFolder);
            DiscBudget budget = view.Budget!;
            Assert.Equal(1_500_000, budget.TitleBytes);
            Assert.Equal(315_000, budget.MenuBytes);
            Assert.Equal(1_500_000 + 315_000 + DiscBudgetOptions.DefaultReserveBytes, budget.PlannedBytes);
            Assert.True(budget.IsComplete);
            Assert.Equal(budget.UsedBytes, view.Bar.Used);
            Assert.Equal(Bd25 - (long)Math.Floor(Bd25 * 0.03), view.Bar.Usable);
            Assert.Equal(Bd25, view.Bar.Capacity);
            Assert.Same(ViewParts.OkBrush, view.Bar.Fill);
            TextBlock usage = PlanTestUi.Find<TextBlock>(view, "BudgetUsage");
            Assert.Equal(PlanBudgetView.UsageLine(budget), usage.Text);
            Assert.StartsWith("Used 0.10 GB of 24.27 GB usable (capacity 25.03 GB, safety margin 0.75 GB); 24.17 GB left.", usage.Text, StringComparison.Ordinal);
            Assert.Contains(PlanTestUi.All<TextBlock>(view), t => t.Text == "Title 1: The Film");
            window.Close();
        }

        [AvaloniaFact]
        public async Task WithoutAClipsFolderItAsksOnceAndExplains()
        {
            using PlanTestFiles files = new();
            PlanTestShell shell = new();
            PlanBudgetView view = new(shell, files.PlanPath, new PlanFolderMemory(null));
            Window window = PlanTestUi.Host(view);
            await view.RefreshAsync();
            await view.RefreshAsync();

            Assert.Single(shell.FolderPrompts);
            Assert.Null(view.Budget);
            Assert.StartsWith("Choose the clips folder", view.Message, StringComparison.Ordinal);
            window.Close();
        }

        [AvaloniaFact]
        public async Task AChosenFolderIsUsedAndMissingClipsAreProblems()
        {
            using PlanTestFiles files = new();
            string mux = files.CreateClips(Path.Combine("deep", "mux"), 2_000_000);
            PlanTestShell shell = new();
            shell.FolderPicks.Enqueue(mux);
            PlanFolderMemory memory = new(null);
            PlanBudgetView view = new(shell, files.PlanPath, memory);
            Window window = PlanTestUi.Host(view);
            Assert.True(await PlanTestUi.WaitAsync(() => view.Budget is not null));

            Assert.Single(shell.FolderPrompts);
            Assert.Equal(mux, memory.Get(files.PlanPath).ClipsFolder);
            Assert.Equal(2_000_000, view.Budget!.TitleBytes);
            Assert.False(view.Budget.IsComplete);
            Assert.Contains(view.Budget.Problems, p => p.StartsWith("Title 2 (x-extra): no clip", StringComparison.Ordinal));
            Assert.Contains(PlanTestUi.All<SelectableTextBlock>(view), t => t.Text!.StartsWith("Title 2 (x-extra)", StringComparison.Ordinal));
            window.Close();
        }

        [AvaloniaFact]
        public async Task ABuiltDiscIsMeasuredAndItsSizeIsTheUsedFigure()
        {
            using PlanTestFiles files = new();
            string clips = files.CreateClips("clips", 1_000_000, 500_000);
            string disc = Path.Combine(files.Root, "disc");
            Directory.CreateDirectory(Path.Combine(disc, "BDMV", "STREAM"));
            File.WriteAllBytes(Path.Combine(disc, "BDMV", "STREAM", "00100.m2ts"), new byte[400_000]);
            File.WriteAllBytes(Path.Combine(disc, "BDMV", "index.bdmv"), new byte[1_000]);
            PlanFolderMemory memory = new(null);
            memory.Update(files.PlanPath, f => f with { BuiltDiscFolder = disc });
            PlanBudgetView view = new(new PlanTestShell(), files.PlanPath, memory);
            Window window = PlanTestUi.Host(view);
            await view.RefreshAsync();

            Assert.Equal(401_000, view.Budget!.MeasuredBytes);
            Assert.Equal(401_000, view.Budget.UsedBytes);
            Assert.Equal(BudgetSizeSource.Measured, view.Budget.Menus[0].Source);
            Assert.Equal(400_000, view.Budget.Menus[0].Bytes);
            window.Close();
        }

        [AvaloniaFact]
        public void TheBarAndTheUsageLineShowOverBudget()
        {
            CapacityBar bar = new();
            bar.Show(100, 90, 120);
            Assert.Same(ViewParts.WarningBrush, bar.Fill);
            bar.Show(130, 90, 120);
            Assert.Same(ViewParts.FailedBrush, bar.Fill);
            bar.Show(80, 90, 120);
            Assert.Same(ViewParts.OkBrush, bar.Fill);

            DiscBudget over = new([], [], 24_500_000_000, 0, 0, 24_500_000_000, null, 24_500_000_000, Bd25, 750_759_444, Bd25 - 750_759_444, []);
            Assert.True(over.IsOverBudget);
            Assert.Equal(
                "Used 24.50 GB of 24.27 GB usable (capacity 25.03 GB, safety margin 0.75 GB); OVER BUDGET by 0.23 GB.",
                PlanBudgetView.UsageLine(over));
        }

        [AvaloniaFact]
        public void FolderMemorySurvivesARestartAndIgnoresABrokenFile()
        {
            string path = Path.Combine(Path.GetTempPath(), "BluRayMakerPro9000.Ui.Tests", Guid.NewGuid().ToString("N"), "plan-folders.json");
            try
            {
                PlanFolderMemory first = new(path);
                first.Update(@"C:\plans\disc-plan.json", f => f with { ClipsFolder = @"C:\clips" });

                PlanFolderMemory second = new(path);

                Assert.Equal(@"C:\clips", second.Get(@"c:\PLANS\disc-plan.json").ClipsFolder);
                File.WriteAllText(path, "{ broken");
                Assert.Null(new PlanFolderMemory(path).Get(@"C:\plans\disc-plan.json").ClipsFolder);
            }
            finally
            {
                Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
            }
        }
    }
}
