using BluRayMakerPro9000.AppSupport.Budget;
using BluRayMakerPro9000.AppSupport.Tests.Fakes;
using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.AppSupport.Tests.Budget
{
    /// <summary>The disc byte budget, over a fake file system.</summary>
    public sealed class DiscBudgetCalculatorTests
    {
        // A rooted path on every platform: the calculator resolves menu files to full paths.
        private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\work" : "/work";
        private static readonly string Clips = Path.Combine(Root, "clips");
        private static readonly string PlanFolder = Path.Combine(Root, "menus");

        private static AuthoringPlan Plan()
        {
            PlanButton button = new(1, "b", 0, 0, 10, 10, "n.rgba", "n.rgba", "n.rgba", 1, 1, 1, 1, new PlanAction("playTitle", Title: 1));
            return new AuthoringPlan(
                AuthoringPlan.FormatName,
                1,
                "Disc",
                "DISC",
                0,
                [
                    new PlanTitle("film", "Film", "film", 1, 0, [new PlanChapter(1, 0, "Start")]),
                    new PlanTitle("x-extra", "Extra", "x-extra", 1, 0, [new PlanChapter(1, 0, "Start")]),
                ],
                [
                    new PlanMenu("main", "media/main.264", "media/main.ac3", false, [new PlanPage(0, 0xFFFF, [button])]),
                    new PlanMenu("film-film", "media/film.264", "media/film.ac3", false, [new PlanPage(0, 0xFFFF, [button with { Id = 2, Up = 2, Down = 2, Left = 2, Right = 2 }])]),
                ]);
        }

        private static string Stream(string clip, string file = "00000.m2ts") => Path.Combine(Clips, clip + "_bd", "BDMV", "STREAM", file);

        private static FakeFileSystem Files()
        {
            FakeFileSystem files = new();
            files.AddFile(Stream("film"), 4_000_000_000);
            files.AddFile(Stream("x-extra"), 500_000_000);
            files.AddFile(Path.Combine(PlanFolder, "media", "main.264"), 10_000_000);
            files.AddFile(Path.Combine(PlanFolder, "media", "main.ac3"), 1_000_000);
            files.AddFile(Path.Combine(PlanFolder, "media", "film.264"), 20_000_000);
            files.AddFile(Path.Combine(PlanFolder, "media", "film.ac3"), 2_000_000);
            return files;
        }

        [Fact]
        public void SumsTitleClipsAndEstimatesMenusAgainstTheBd25Budget()
        {
            DiscBudget budget = new DiscBudgetCalculator(Files()).Calculate(Plan(), new DiscBudgetOptions(Clips, PlanFolder));

            Assert.Equal([4_000_000_000L, 500_000_000L], budget.Titles.Select(t => t.Bytes));
            Assert.All(budget.Titles, t => Assert.Equal(BudgetSizeSource.Measured, t.Source));
            Assert.Equal([Stream("film")], budget.Titles[0].Files);
            Assert.Equal([11_550_000L, 23_100_000L], budget.Menus.Select(m => m.Bytes));
            Assert.All(budget.Menus, m => Assert.Equal(BudgetSizeSource.Estimated, m.Source));
            Assert.Equal(4_500_000_000, budget.TitleBytes);
            Assert.Equal(34_650_000, budget.MenuBytes);
            Assert.Equal(4_634_650_000, budget.PlannedBytes);
            Assert.Null(budget.MeasuredBytes);
            Assert.Equal(budget.PlannedBytes, budget.UsedBytes);
            Assert.Equal(DomainLimits.Bd25CapacityBytes, budget.CapacityBytes);
            Assert.Equal(750_759_444, budget.SafetyMarginBytes);
            Assert.Equal(24_274_555_372, budget.UsableBytes);
            Assert.Equal(24_274_555_372 - 4_634_650_000, budget.RemainingBytes);
            Assert.False(budget.IsOverBudget);
            Assert.Equal(0, budget.OverBudgetBytes);
            Assert.True(budget.IsComplete);
            Assert.Empty(budget.Problems);
        }

        [Fact]
        public void CountsEveryStreamFileOfAClipAndNothingElse()
        {
            FakeFileSystem files = Files();
            files.AddFile(Stream("film", "00001.m2ts"), 1_000);
            files.AddFile(Stream("film", "notes.txt"), 7);
            files.AddFile(Path.Combine(Clips, "film_bd", "BDMV", "CLIPINF", "00000.clpi"), 9);

            DiscBudget budget = new DiscBudgetCalculator(files).Calculate(Plan(), new DiscBudgetOptions(Clips, PlanFolder));

            Assert.Equal(4_000_001_000, budget.Titles[0].Bytes);
            Assert.Equal(2, budget.Titles[0].Files.Count);
        }

        [Fact]
        public void AMissingClipIsReportedAndLeavesTheBudgetIncomplete()
        {
            FakeFileSystem files = Files();
            files.Files.Remove(Stream("x-extra"));

            DiscBudget budget = new DiscBudgetCalculator(files).Calculate(Plan(), new DiscBudgetOptions(Clips, PlanFolder));

            Assert.Equal(BudgetSizeSource.Unknown, budget.Titles[1].Source);
            Assert.Equal(0, budget.Titles[1].Bytes);
            Assert.False(budget.IsComplete);
            Assert.Contains(budget.Problems, p => p.Contains("x-extra", StringComparison.Ordinal));
        }

        [Fact]
        public void MenusWithoutAPlanFolderAreUnknown()
        {
            DiscBudget budget = new DiscBudgetCalculator(Files()).Calculate(Plan(), new DiscBudgetOptions(Clips));

            Assert.All(budget.Menus, m => Assert.Equal(BudgetSizeSource.Unknown, m.Source));
            Assert.Equal(0, budget.MenuBytes);
            Assert.False(budget.IsComplete);
            Assert.Equal(2, budget.Problems.Count);
        }

        [Fact]
        public void ABuiltDiscFolderIsMeasuredAndSizesTheMenus()
        {
            FakeFileSystem files = Files();
            string disc = Path.Combine(Root, "disc");
            files.AddFile(Path.Combine(disc, "BDMV", "index.bdmv"), 100);
            files.AddFile(Path.Combine(disc, "BDMV", "STREAM", "00001.m2ts"), 4_000_000_000);
            files.AddFile(Path.Combine(disc, "BDMV", "STREAM", "00002.m2ts"), 500_000_000);
            files.AddFile(Path.Combine(disc, "BDMV", "STREAM", "00100.m2ts"), 12_000_000);
            files.AddFile(Path.Combine(disc, "BDMV", "STREAM", "00101.m2ts"), 24_000_000);
            files.AddFile(Path.Combine(disc, "CERTIFICATE", "id.bdmv"), 50);

            DiscBudget budget = new DiscBudgetCalculator(files).Calculate(Plan(), new DiscBudgetOptions(Clips, PlanFolder, disc));

            Assert.Equal([12_000_000L, 24_000_000L], budget.Menus.Select(m => m.Bytes));
            Assert.All(budget.Menus, m => Assert.Equal(BudgetSizeSource.Measured, m.Source));
            Assert.Equal(4_536_000_150, budget.MeasuredBytes);
            Assert.Equal(4_536_000_150, budget.UsedBytes);
            Assert.Equal(4_636_000_000, budget.PlannedBytes);
        }

        [Fact]
        public void AnIsoIsMeasured()
        {
            FakeFileSystem files = Files();
            string iso = Path.Combine(Root, "disc.iso");
            files.AddFile(iso, 23_948_623_872);

            DiscBudget budget = new DiscBudgetCalculator(files).Calculate(Plan(), new DiscBudgetOptions(Clips, PlanFolder, iso));

            Assert.Equal(23_948_623_872, budget.UsedBytes);
            Assert.All(budget.Menus, m => Assert.Equal(BudgetSizeSource.Estimated, m.Source));
            Assert.False(budget.IsOverBudget);
            Assert.Equal(24_274_555_372 - 23_948_623_872, budget.RemainingBytes);
        }

        [Fact]
        public void AMissingBuiltDiscIsReportedAndThePlanIsUsed()
        {
            DiscBudget budget = new DiscBudgetCalculator(Files()).Calculate(Plan(), new DiscBudgetOptions(Clips, PlanFolder, Path.Combine(Root, "none.iso")));

            Assert.Null(budget.MeasuredBytes);
            Assert.Equal(budget.PlannedBytes, budget.UsedBytes);
            Assert.Contains(budget.Problems, p => p.Contains("none.iso", StringComparison.Ordinal));
        }

        [Fact]
        public void EatingIntoTheMarginIsOverBudgetAndPastTheCapacityExceedsIt()
        {
            FakeFileSystem files = Files();
            files.Sizes[Stream("film")] = 24_000_000_000;

            DiscBudget over = new DiscBudgetCalculator(files).Calculate(Plan(), new DiscBudgetOptions(Clips, PlanFolder));

            Assert.True(over.IsOverBudget);
            Assert.False(over.ExceedsCapacity);
            Assert.Equal(over.UsedBytes - over.UsableBytes, over.OverBudgetBytes);
            Assert.True(over.RemainingBytes < 0);

            files.Sizes[Stream("film")] = 26_000_000_000;
            DiscBudget full = new DiscBudgetCalculator(files).Calculate(Plan(), new DiscBudgetOptions(Clips, PlanFolder));

            Assert.True(full.ExceedsCapacity);
            Assert.True(full.FractionUsed > 1);
        }

        [Fact]
        public void TheMarginReserveAndCapacityAreInputs()
        {
            DiscBudget budget = new DiscBudgetCalculator(Files()).Calculate(Plan(),
                new DiscBudgetOptions(Clips, PlanFolder, CapacityBytes: 10_000_000_000, SafetyMarginFraction: 0.1, ReserveBytes: 0));

            Assert.Equal(1_000_000_000, budget.SafetyMarginBytes);
            Assert.Equal(9_000_000_000, budget.UsableBytes);
            Assert.Equal(4_534_650_000, budget.UsedBytes);
        }

        [Theory]
        [InlineData(0, 0.03, 0, 1.05)]
        [InlineData(1000, 1.0, 0, 1.05)]
        [InlineData(1000, -0.1, 0, 1.05)]
        [InlineData(1000, 0.03, -1, 1.05)]
        [InlineData(1000, 0.03, 0, 0.9)]
        public void InvalidOptionsAreRejected(long capacity, double margin, long reserve, double factor)
        {
            DiscBudgetCalculator calculator = new(Files());

            Assert.ThrowsAny<ArgumentException>(() => calculator.Calculate(Plan(),
                new DiscBudgetOptions(Clips, PlanFolder, null, capacity, margin, reserve, factor)));
        }
    }
}
