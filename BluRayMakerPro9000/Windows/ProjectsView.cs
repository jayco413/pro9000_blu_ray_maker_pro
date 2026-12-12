using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows
{
    /// <summary>The project list: open, create, import and export projects.</summary>
    internal sealed class ProjectsView : UserControl
    {
        private readonly IStudioShell _shell;
        private readonly ListBox _list = new() { Name = "ProjectList" };
        private readonly CheckBox _archived = new() { Content = "Show archived", Name = "ShowArchived" };
        private readonly TextBlock _message = ViewParts.Hint(string.Empty, "ProjectsMessage");

        /// <summary>Initializes a new instance of the <see cref="ProjectsView"/> class.</summary>
        public ProjectsView(IStudioShell shell)
        {
            _shell = shell;
            _list.ItemTemplate = new FuncDataTemplate<Project>((project, _) => project is null ? new TextBlock() : Row(project));
            _list.DoubleTapped += async (_, _) => await OpenSelectedAsync();
            _list.KeyDown += async (_, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    await OpenSelectedAsync();
                }
            };
            _archived.IsCheckedChanged += async (_, _) => await RefreshAsync();

            DockPanel top = new() { Margin = new Thickness(10, 8) };
            DockPanel.SetDock(_archived, Dock.Right);
            top.Children.Add(_archived);
            top.Children.Add(_message);

            DockPanel content = new();
            DockPanel.SetDock(top, Dock.Top);
            content.Children.Add(top);
            content.Children.Add(_list);

            Content = ViewParts.Body(
                content,
                ViewParts.ButtonStrip(
                    ViewParts.IconButton("ProjectsOpen", "titles", "Open", async (_, _) => await OpenSelectedAsync(), "Open the selected project"),
                    ViewParts.IconButton("ProjectsNew", "new", "New", async (_, _) => await _shell.GoAsync("new")),
                    ViewParts.IconButton("ProjectsImport", "open-plan", "Import", async (_, _) => await ImportAsync(), "Import a project file"),
                    ViewParts.IconButton("ProjectsExport", "build", "Export", async (_, _) => await ExportAsync(), "Export the selected project to a file"),
                    ViewParts.IconButton("ProjectsRefresh", "validate", "Refresh", async (_, _) => await RefreshAsync())));
            AttachedToVisualTree += async (_, _) => await RefreshAsync();
        }

        private static Control Row(Project project)
        {
            return new StackPanel
            {
                Margin = new Thickness(2),
                Children =
                {
                    new TextBlock
                    {
                        Text = project.IsArchived ? $"{project.DisplayName}  (archived)" : project.DisplayName,
                        FontWeight = Avalonia.Media.FontWeight.SemiBold,
                    },
                    new TextBlock { Text = $"{project.Slug}   ·   disc title \"{project.DiscTitle}\"   ·   {project.VideoSystem}", FontSize = 11, Opacity = 0.75 },
                },
            };
        }

        private async Task RefreshAsync()
        {
            try
            {
                List<Project> projects = await _shell.Session.Projects.ListProjectsAsync(_archived.IsChecked == true, CancellationToken.None);
                _list.ItemsSource = projects;
                _message.Text = projects.Count == 0
                    ? "No projects yet. Click New to start one, or Import a project file."
                    : $"{projects.Count} project{(projects.Count == 1 ? string.Empty : "s")}. Double-click one to open it.";
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _list.ItemsSource = null;
                _message.Text = $"Could not list the projects: {ex.Message}";
            }
        }

        private async Task OpenSelectedAsync()
        {
            if (_list.SelectedItem is Project project)
            {
                await _shell.OpenProjectAsync(project.Slug);
            }
            else
            {
                _message.Text = "Select a project first.";
            }
        }

        private async Task ImportAsync()
        {
            string? path = await _shell.PickOpenFileAsync("Import a project", "Project files", "*.json");
            if (path is null)
            {
                return;
            }

            try
            {
                await _shell.Session.Projects.ImportAsync(path, targetSlug: null, assignNewIds: false, CancellationToken.None);
                _shell.SetStatus($"Imported {Path.GetFileName(path)}.");
                await RefreshAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await _shell.AlertAsync("Import", ex.Message);
            }
        }

        private async Task ExportAsync()
        {
            if (_list.SelectedItem is not Project project)
            {
                _message.Text = "Select the project to export first.";
                return;
            }

            string? path = await _shell.PickSaveFileAsync("Export the project", $"{project.Slug}.project.json", "Project files", "*.json");
            if (path is null)
            {
                return;
            }

            try
            {
                AppSupport.Services.ProjectExportResult result = await _shell.Session.Projects.ExportAsync(project.Slug, path, CancellationToken.None);
                _shell.SetStatus(result.Changed ? $"Exported {project.Slug} to {result.Path}." : $"{result.Path} was already up to date.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                await _shell.AlertAsync("Export", ex.Message);
            }
        }
    }
}
