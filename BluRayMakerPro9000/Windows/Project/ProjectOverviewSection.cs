using Avalonia.Controls;
using BluRayMakerPro9000.AppSupport.Budget;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>The project's settings: names, video system, region, capacity, safety margin, first-play and top menus.</summary>
    internal sealed class ProjectOverviewSection : ProjectSection
    {
        private readonly TextBox _displayName = ProjectForms.Box("OverviewDisplayName");
        private readonly TextBox _discTitle = ProjectForms.Box("OverviewDiscTitle");
        private readonly ComboBox _videoSystem = ProjectForms.Combo("OverviewVideoSystem", ProjectForms.EnumChoices<VideoSystem>().Select(c => c with { Label = c.Value.ToString().ToUpperInvariant() }));
        private readonly CheckBox _regionFree = new() { Name = "OverviewRegionFree", Content = "Region-free (plays in every region)" };
        private readonly TextBox _capacity = ProjectForms.Box("OverviewCapacity", "25,025,314,816 or 25 GB");
        private readonly TextBox _margin = ProjectForms.Box("OverviewSafetyMargin", "0, 500 MB, 1 GiB");
        private readonly ComboBox _firstPlay = new() { Name = "OverviewFirstPlayMenu", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        private readonly ComboBox _topMenu = new() { Name = "OverviewTopMenu", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        private readonly TextBlock _sizes = ViewParts.Hint(string.Empty, "OverviewSizes");
        private readonly TextBlock _record = ViewParts.Hint(string.Empty, "OverviewRecord");
        private Project? _project;

        /// <summary>Initializes a new instance of the <see cref="ProjectOverviewSection"/> class.</summary>
        public ProjectOverviewSection(IStudioShell shell, string slug)
            : base(shell, slug, "Overview")
        {
            _capacity.TextChanged += (_, _) => ShowSizes();
            _margin.TextChanged += (_, _) => ShowSizes();
            Grid form = ProjectForms.Form(
                1,
                ("Display name", _displayName),
                ("Disc title", _discTitle),
                ("Video system", _videoSystem),
                ("Region", _regionFree),
                ("Disc capacity", _capacity),
                ("Safety margin", _margin),
                ("First-play menu", _firstPlay),
                ("Top menu", _topMenu));
            StackPanel content = new() { Spacing = 8, Children = { form, _sizes, _record } };
            Layout(
                $"Project {slug}",
                new ScrollViewer { Content = content },
                ViewParts.ButtonStrip(
                    ViewParts.IconButton("OverviewSave", "validate", "Save", async (_, _) => await Start(SaveAsync), "Save the project settings"),
                    ViewParts.IconButton("OverviewReload", "projects", "Reload", async (_, _) => await RefreshAsync(), "Discard edits and reload")));
        }

        /// <inheritdoc />
        protected override async Task LoadAsync()
        {
            ProjectSnapshot snapshot = await Shell.Session.Projects.GetSnapshotAsync(Slug, CancellationToken.None);
            Show(snapshot);
        }

        private void Show(ProjectSnapshot snapshot)
        {
            Project project = snapshot.Project;
            _project = project;
            _displayName.Text = project.DisplayName;
            _discTitle.Text = project.DiscTitle;
            ProjectForms.Select(_videoSystem, project.VideoSystem);
            _regionFree.IsChecked = project.IsRegionFree;
            _capacity.Text = ProjectFormat.FormatBytesForEditing(project.DiscCapacityBytes);
            _margin.Text = ProjectFormat.FormatBytesForEditing(project.SafetyMarginBytes);
            List<Choice<Guid?>> menus = [new Choice<Guid?>(null, "(none)"), .. snapshot.Menus.OrderBy(m => m.MenuName, StringComparer.Ordinal).Select(m => new Choice<Guid?>(m.MenuId, m.MenuName))];
            _firstPlay.ItemsSource = menus;
            _topMenu.ItemsSource = menus.ToList();
            ProjectForms.Select(_firstPlay, project.FirstPlayMenuId);
            ProjectForms.Select(_topMenu, project.TopMenuId);
            _record.Text = project.Audit is { } audit
                ? $"Version {project.RowVersion}, last changed {audit.ModifiedDate.ToLocalTime():yyyy-MM-dd HH:mm} by {audit.ModifiedBy}."
                : $"Version {project.RowVersion}.";
        }

        private void ShowSizes()
        {
            string capacity = ProjectFormat.TryParseBytes(_capacity.Text, out long c) ? DiscSizeFormatter.Format(c) : "not a size";
            string margin = ProjectFormat.TryParseBytes(_margin.Text, out long m) ? DiscSizeFormatter.Format(m) : "not a size";
            _sizes.Text = $"Capacity {capacity}; safety margin {margin}. BD-25 is 25,025,314,816 bytes, BD-50 is 50,050,629,632 bytes.";
        }

        private async Task SaveAsync()
        {
            if (_project is null)
            {
                await RefreshAsync();
                return;
            }

            Project loaded = _project;
            await RunAsync(
                async () =>
                {
                    List<ValidationIssue> problems = [];
                    if (!ProjectFormat.TryParseBytes(_capacity.Text, out long capacity))
                    {
                        problems.Add(ValidationIssue.Error("project.capacity", "project", "the disc capacity is not a size (bytes, or a number with GB/GiB/MB)."));
                    }

                    if (!ProjectFormat.TryParseBytes(_margin.Text, out long margin))
                    {
                        problems.Add(ValidationIssue.Error("project.capacity", "project", "the safety margin is not a size (bytes, or a number with GB/GiB/MB)."));
                    }

                    if (problems.Count > 0)
                    {
                        throw new AppSupport.Services.StudioValidationException(problems);
                    }

                    Project edited = loaded with
                    {
                        DisplayName = (_displayName.Text ?? string.Empty).Trim(),
                        DiscTitle = (_discTitle.Text ?? string.Empty).Trim(),
                        VideoSystem = ProjectForms.Selected(_videoSystem, loaded.VideoSystem),
                        IsRegionFree = _regionFree.IsChecked == true,
                        DiscCapacityBytes = capacity,
                        SafetyMarginBytes = margin,
                        FirstPlayMenuId = ProjectForms.Selected<Guid?>(_firstPlay, null),
                        TopMenuId = ProjectForms.Selected<Guid?>(_topMenu, null),
                    };
                    await Shell.Session.Projects.UpdateProjectAsync(Slug, edited, CancellationToken.None);
                    await LoadAsync();
                },
                "Saved the project settings.");
        }
    }
}
