using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Values;
using BluRayMakerPro9000.Shell;
using BluRayMakerPro9000.Windows.ProjectWindows;
using JayCo413.AvaloniaMdi;
using static BluRayMakerPro9000.Ui.Tests.ProjectTestUi;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>The project explorer, driven headlessly against the loopback test database.</summary>
    public sealed class ProjectExplorerTests
    {
        private static readonly CancellationToken None = CancellationToken.None;
        private readonly ProjectTestDatabase _database;

        public ProjectExplorerTests(ProjectTestDatabase database)
        {
            _database = database;
        }

        private async Task<(ProjectTestShell Shell, string Slug)> NewProjectAsync(string stem)
        {
            ProjectTestShell shell = new(_database.CreateSession());
            string slug = _database.NewSlug(stem);
            await shell.Session.Projects.CreateProjectAsync(slug, $"Test {slug}", null, None);
            return (shell, slug);
        }

        private static ProjectExplorerView ExplorerOf(MdiWindow window) => Assert.IsType<ProjectExplorerView>(window.Content);

        [AvaloniaFact]
        public async Task TheExplorerOpensOnTheTabAskedForAndSwitchesTabsWhenAskedAgain()
        {
            _database.RequireServer();
            (ProjectTestShell shell, string slug) = await NewProjectAsync("tabs");
            using (shell)
            {
                MdiWindow window = shell.Windows.ProjectExplorer(slug, ProjectTab.Overview);
                ProjectExplorerView explorer = ExplorerOf(window);
                await explorer.CurrentSection!.Pending;
                Assert.Equal(ProjectTab.Overview, explorer.CurrentTab);
                Assert.Equal($"Test {slug}", Find<TextBox>(window, "OverviewDisplayName").Text);

                MdiWindow again = shell.Windows.ProjectExplorer(slug, ProjectTab.Validation);

                Assert.Same(window, again);
                Assert.Equal(ProjectTab.Validation, explorer.CurrentTab);
                Assert.IsType<ProjectValidationSection>(explorer.CurrentSection);
                Assert.Single(shell.Windows.OpenKeys, k => k == $"project:{slug}");
                await explorer.CurrentSection!.Pending;

                Click(window, "NavMenus");
                Assert.Contains($"menus:{slug}", shell.Windows.OpenKeys);
            }
        }

        [AvaloniaFact]
        public async Task TitlesAndChaptersAreAddedEditedAndDeletedThroughTheForms()
        {
            _database.RequireServer();
            (ProjectTestShell shell, string slug) = await NewProjectAsync("titles");
            using (shell)
            {
                string media = ProjectTestFiles.Create("feature-a.mkv");
                Asset asset = await shell.Session.Projects.AddAssetAsync(slug, AssetKind.Video, media, "Feature A", RightsStatus.Owned, null, None);
                MdiWindow window = shell.Windows.ProjectExplorer(slug, ProjectTab.Titles);
                ProjectExplorerView explorer = ExplorerOf(window);
                ProjectTitlesSection titles = explorer.Section<ProjectTitlesSection>(ProjectTab.Titles);
                await titles.Pending;

                Type(window, "TitleName", "Harbor Lights");
                Type(window, "TitleProductionNumber", "07");
                Type(window, "TitleYear", "1998");
                Choose<Guid?>(window, "TitleAsset", asset.AssetId);
                Type(window, "TitleIn", "00:00:10.000");
                Type(window, "TitleOut", "00:20:10.000");
                Click(window, "TitleAdd");
                await titles.Pending;

                TitleSummary stored = Assert.Single(await shell.Session.Projects.ListTitlesAsync(slug, None));
                Assert.Equal("Harbor Lights", stored.Title.DisplayName);
                Assert.Equal("07", stored.Title.ProductionNumber);
                Assert.Equal(1998, stored.Title.ReleaseYear);
                Assert.Equal(Timecode.FromMilliseconds(20 * 60 * 1000), stored.Duration);
                Assert.Equal(1, stored.SegmentCount);
                Assert.Equal(stored.Title.TitleId, Assert.IsType<TitleSummary>(titles.List.SelectedItem).Title.TitleId);
                Assert.Contains("Added", titles.Message.Text);

                // Edit: the segment fields are locked; the details are saved.
                Assert.False(Find<ComboBox>(window, "TitleAsset").IsEnabled);
                Type(window, "TitleName", "Harbor Lights (1998)");
                Find<CheckBox>(window, "TitlePlayAll").IsChecked = true;
                Click(window, "TitleSave");
                await titles.Pending;
                Title edited = Assert.Single(await shell.Session.Projects.ListTitlesAsync(slug, None)).Title;
                Assert.Equal("Harbor Lights (1998)", edited.DisplayName);
                Assert.True(edited.IsInPlayAll);

                // A bad year is refused in the form, with the issue listed.
                Type(window, "TitleYear", "soon");
                Click(window, "TitleSave");
                await titles.Pending;
                Assert.NotEmpty(titles.Issues.Children);
                Assert.Contains("refused", titles.Message.Text);

                // Chapters of the title.
                Assert.Same(window, shell.Windows.ProjectExplorer(slug, ProjectTab.Chapters));
                ProjectChaptersSection chapters = explorer.Section<ProjectChaptersSection>(ProjectTab.Chapters);
                await chapters.Pending;
                Assert.Equal(edited.TitleId, ProjectForms.Selected<Guid?>(chapters.TitlePicker, null));

                Type(window, "ChapterName", "Opening");
                Type(window, "ChapterStart", "00:00:00.000");
                Click(window, "ChapterAdd");
                await chapters.Pending;
                Click(window, "ChapterNew");
                Type(window, "ChapterName", "Past the end");
                Type(window, "ChapterStart", "00:30:00.000");
                Click(window, "ChapterAdd");
                await chapters.Pending;
                Assert.Contains("refused", chapters.Message.Text);
                Assert.NotEmpty(chapters.Issues.Children);

                Type(window, "ChapterStart", "00:10:00.000");
                Type(window, "ChapterName", "Middle");
                Click(window, "ChapterAdd");
                await chapters.Pending;
                (_, IReadOnlyList<Chapter> stored2) = await shell.Session.Projects.ListChaptersAsync(slug, edited.TitleId.ToString(), None);
                Assert.Equal(["Opening", "Middle"], stored2.Select(c => c.ChapterName).ToArray());
                Assert.Equal(2, ((IEnumerable<Chapter>)chapters.List.ItemsSource!).Count());

                // Edit the first chapter, then delete it (confirmed): the other is renumbered.
                chapters.List.SelectedItem = ((IEnumerable<Chapter>)chapters.List.ItemsSource!).First();
                ProjectTestShell.Pump();
                Assert.Equal("Opening", Find<TextBox>(window, "ChapterName").Text);
                Type(window, "ChapterName", "Titles");
                Click(window, "ChapterSave");
                await chapters.Pending;
                Assert.Equal("Titles", (await shell.Session.Projects.ListChaptersAsync(slug, edited.TitleId.ToString(), None)).Chapters[0].ChapterName);

                chapters.List.SelectedItem = ((IEnumerable<Chapter>)chapters.List.ItemsSource!).First();
                Click(window, "ChapterDelete");
                await chapters.Pending;
                Assert.Single(shell.Questions);
                Chapter left = Assert.Single((await shell.Session.Projects.ListChaptersAsync(slug, edited.TitleId.ToString(), None)).Chapters);
                Assert.Equal(("Middle", 1), (left.ChapterName, left.ChapterNumber));

                // Deleting the title asks first; "no" keeps it.
                shell.ConfirmAnswer = false;
                explorer.ShowTab(ProjectTab.Titles);
                await titles.Pending;
                titles.List.SelectedItem = ((IEnumerable<TitleSummary>)titles.List.ItemsSource!).First();
                Click(window, "TitleDelete");
                await titles.Pending;
                Assert.Single(await shell.Session.Projects.ListTitlesAsync(slug, None));
                shell.ConfirmAnswer = true;
                Click(window, "TitleDelete");
                await titles.Pending;
                Assert.Empty(await shell.Session.Projects.ListTitlesAsync(slug, None));
            }
        }

        [AvaloniaFact]
        public async Task OverviewSavesSettingsAndReloadsAfterSomeoneElseChangedTheProject()
        {
            _database.RequireServer();
            (ProjectTestShell shell, string slug) = await NewProjectAsync("overview");
            using (shell)
            {
                MdiWindow window = shell.Windows.ProjectExplorer(slug, ProjectTab.Overview);
                ProjectOverviewSection overview = ExplorerOf(window).Section<ProjectOverviewSection>(ProjectTab.Overview);
                await overview.Pending;

                Type(window, "OverviewDisplayName", "Sample Disc (test)");
                Type(window, "OverviewCapacity", "50 GB");
                Type(window, "OverviewSafetyMargin", "500 MB");
                Choose(window, "OverviewVideoSystem", VideoSystem.Pal);
                Find<CheckBox>(window, "OverviewRegionFree").IsChecked = false;
                Click(window, "OverviewSave");
                await overview.Pending;

                Project saved = (await shell.Session.Projects.GetSnapshotAsync(slug, None)).Project;
                Assert.Equal("Sample Disc (test)", saved.DisplayName);
                Assert.Equal(50_000_000_000, saved.DiscCapacityBytes);
                Assert.Equal(500_000_000, saved.SafetyMarginBytes);
                Assert.Equal(VideoSystem.Pal, saved.VideoSystem);
                Assert.False(saved.IsRegionFree);
                Assert.Equal("50,000,000,000", Find<TextBox>(window, "OverviewCapacity").Text);

                // Someone else saves first: our save is refused, the latest version is shown.
                await shell.Session.Projects.UpdateProjectAsync(slug, saved with { DisplayName = "Changed elsewhere" }, None);
                Type(window, "OverviewDisplayName", "Mine");
                Click(window, "OverviewSave");
                await overview.Pending;

                Assert.Contains("Someone else changed", overview.Message.Text);
                Assert.Equal("Changed elsewhere", Find<TextBox>(window, "OverviewDisplayName").Text);
                Assert.Equal("Changed elsewhere", (await shell.Session.Projects.GetSnapshotAsync(slug, None)).Project.DisplayName);

                // A margin larger than the capacity is refused with the service's issue.
                Type(window, "OverviewSafetyMargin", "60 GB");
                Click(window, "OverviewSave");
                await overview.Pending;
                Assert.NotEmpty(overview.Issues.Children);
            }
        }

        [AvaloniaFact]
        public async Task AssetsAreRecordedByPathAndAssetsInUseAreNotDeleted()
        {
            _database.RequireServer();
            (ProjectTestShell shell, string slug) = await NewProjectAsync("assets");
            using (shell)
            {
                byte[] bytes = [0x89, 0x50, 0x4E, 0x47, 1, 2, 3];
                string poster = ProjectTestFiles.Create("poster-art.png", bytes);
                DateTime written = File.GetLastWriteTimeUtc(poster);
                MdiWindow window = shell.Windows.ProjectExplorer(slug, ProjectTab.Assets);
                ProjectAssetsSection assets = ExplorerOf(window).Section<ProjectAssetsSection>(ProjectTab.Assets);
                await assets.Pending;

                shell.FileToOpen = poster;
                Click(window, "AssetAdd");
                await assets.Pending;

                Asset added = Assert.Single(await shell.Session.Projects.ListAssetsAsync(slug, None));
                Assert.Equal(AssetKind.Image, added.AssetKind);
                Assert.Equal("poster-art.png", added.DisplayName);
                Assert.Equal(bytes.Length, added.SizeBytes);
                Assert.Equal(bytes, File.ReadAllBytes(poster));
                Assert.Equal(written, File.GetLastWriteTimeUtc(poster));
                Assert.Equal(added.AssetId, Assert.IsType<Asset>(assets.List.SelectedItem).AssetId);

                Type(window, "AssetLabel", "Poster art");
                Choose(window, "AssetRights", RightsStatus.Owned);
                Click(window, "AssetSave");
                await assets.Pending;
                Asset relabeled = Assert.Single(await shell.Session.Projects.ListAssetsAsync(slug, None));
                Assert.Equal(("Poster art", RightsStatus.Owned), (relabeled.DisplayName, relabeled.RightsStatus));

                // In use by a title: the delete is refused before asking, naming the user.
                string video = ProjectTestFiles.Create("feature-b.mkv");
                Asset videoAsset = await shell.Session.Projects.AddAssetAsync(slug, AssetKind.Video, video, "Feature B", RightsStatus.Owned, null, None);
                await shell.Session.Projects.AddTitleAsync(slug, new NewTitleRequest { DisplayName = "Night Train", Asset = videoAsset.AssetId.ToString() }, None);
                await assets.RefreshAsync();
                assets.List.SelectedItem = ((IEnumerable<Asset>)assets.List.ItemsSource!).First(a => a.AssetId == videoAsset.AssetId);
                ProjectTestShell.Pump();
                Assert.Contains("Night Train", Find<SelectableTextBlock>(window, "AssetDetails").Text);
                Click(window, "AssetDelete");
                await assets.Pending;
                Assert.Contains("still used by", assets.Message.Text);
                Assert.Contains("Night Train", assets.Message.Text);
                Assert.Empty(shell.Questions);
                Assert.Equal(2, (await shell.Session.Projects.ListAssetsAsync(slug, None)).Count);

                // Unused: asks, removes the record, leaves the file.
                assets.List.SelectedItem = ((IEnumerable<Asset>)assets.List.ItemsSource!).First(a => a.AssetId == added.AssetId);
                Click(window, "AssetDelete");
                await assets.Pending;
                Assert.Single(shell.Questions);
                Assert.Equal(videoAsset.AssetId, Assert.Single(await shell.Session.Projects.ListAssetsAsync(slug, None)).AssetId);
                Assert.True(File.Exists(poster));
            }
        }

        [AvaloniaFact]
        public async Task ValidationListsTheProjectsIssues()
        {
            _database.RequireServer();
            (ProjectTestShell shell, string slug) = await NewProjectAsync("validation");
            using (shell)
            {
                await shell.Session.Projects.AddTitleAsync(slug, new NewTitleRequest { DisplayName = "Empty title" }, None);
                MdiWindow window = shell.Windows.ProjectExplorer(slug, ProjectTab.Validation);
                ProjectValidationSection validation = ExplorerOf(window).Section<ProjectValidationSection>(ProjectTab.Validation);
                await validation.Pending;

                Assert.NotEmpty(validation.Results.Children);
                Assert.Matches("error|warning|valid", validation.Message.Text!);
                Assert.Contains("Validation of", shell.Status);
            }
        }
    }
}
