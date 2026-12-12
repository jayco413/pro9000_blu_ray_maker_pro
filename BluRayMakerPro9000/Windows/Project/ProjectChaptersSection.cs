using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Domain.Values;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>
    /// The chapters of one title: pick the title, list its chapters, add, edit or delete them. The chapter rules
    /// (numbering, order, inside the title's duration) are checked by the service; their warnings are listed.
    /// </summary>
    internal sealed class ProjectChaptersSection : ProjectSection
    {
        private readonly ComboBox _title = new() { Name = "ChapterTitle", MinWidth = 260 };
        private readonly ListBox _list = new() { Name = "ChapterList" };
        private readonly TextBox _number = ProjectForms.Box("ChapterNumber", "next");
        private readonly TextBox _name = ProjectForms.Box("ChapterName", "Opening");
        private readonly TextBox _start = ProjectForms.Box("ChapterStart", "00:05:00.000");
        private readonly TextBox _thumbnail = ProjectForms.Box("ChapterThumbnail", "optional");
        private readonly TextBlock _titleFacts = ViewParts.Hint(string.Empty, "ChapterTitleFacts");
        private bool _loading;

        /// <summary>Initializes a new instance of the <see cref="ProjectChaptersSection"/> class.</summary>
        public ProjectChaptersSection(IStudioShell shell, string slug)
            : base(shell, slug, "Chapters")
        {
            Avalonia.Automation.AutomationProperties.SetName(_title, "Title");
            _list.ItemTemplate = new FuncDataTemplate<Chapter>((chapter, _) => chapter is null ? new TextBlock() : Row(chapter));
            _list.SelectionChanged += (_, _) => ShowSelected();
            _title.SelectionChanged += async (_, _) =>
            {
                if (!_loading)
                {
                    await RefreshAsync();
                }
            };

            DockPanel picker = new() { Margin = new Thickness(0, 0, 0, 6) };
            TextBlock label = new() { Text = "Title", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            DockPanel.SetDock(label, Dock.Left);
            DockPanel.SetDock(_title, Dock.Left);
            picker.Children.Add(label);
            picker.Children.Add(_title);
            _titleFacts.Margin = new Thickness(10, 0, 0, 0);
            _titleFacts.VerticalAlignment = VerticalAlignment.Center;
            picker.Children.Add(_titleFacts);

            Grid form = ProjectForms.Form(2, ("Number", _number), ("Name", _name), ("Start", _start), ("Thumbnail at", _thumbnail));
            form.Margin = new Thickness(0, 8, 0, 0);
            DockPanel content = new();
            DockPanel.SetDock(picker, Dock.Top);
            DockPanel.SetDock(form, Dock.Bottom);
            content.Children.Add(picker);
            content.Children.Add(form);
            content.Children.Add(_list);
            Layout(
                "Chapters",
                content,
                ViewParts.ButtonStrip(
                    ViewParts.IconButton("ChapterNew", "new", "New", (_, _) => ClearForm(), "Clear the form to add a new chapter"),
                    ViewParts.IconButton("ChapterAdd", "chapters", "Add", async (_, _) => await Start(AddAsync), "Add a chapter from the form"),
                    ViewParts.IconButton("ChapterSave", "validate", "Save changes", async (_, _) => await Start(SaveAsync), "Save the selected chapter"),
                    ViewParts.IconButton("ChapterDelete", "doctor", "Delete", async (_, _) => await Start(DeleteAsync), "Delete the selected chapter"),
                    ViewParts.IconButton("ChapterRefresh", "projects", "Refresh", async (_, _) => await RefreshAsync())));
        }

        /// <summary>Gets the chapter list (tests).</summary>
        public ListBox List => _list;

        /// <summary>Gets the title picker (tests).</summary>
        public ComboBox TitlePicker => _title;

        /// <summary>Selects a title by id (used when opening the chapters of a title).</summary>
        public void SelectTitle(Guid titleId)
        {
            ProjectForms.Select<Guid?>(_title, titleId);
        }

        /// <inheritdoc />
        protected override async Task LoadAsync()
        {
            Guid? wanted = ProjectForms.Selected<Guid?>(_title, null);
            Guid? selectedChapter = (_list.SelectedItem as Chapter)?.ChapterId;
            ProjectSnapshot snapshot = await Shell.Session.Projects.GetSnapshotAsync(Slug, CancellationToken.None);
            IReadOnlyList<TitleSummary> titles = await Shell.Session.Projects.ListTitlesAsync(Slug, CancellationToken.None);
            _loading = true;
            try
            {
                _title.ItemsSource = titles.Select(t => new Choice<Guid?>(t.Title.TitleId, $"{t.Title.SortOrder}. {t.Title.DisplayName}")).ToList();
                ProjectForms.Select(_title, wanted);
                if (_title.SelectedItem is null && titles.Count > 0)
                {
                    _title.SelectedIndex = 0;
                }
            }
            finally
            {
                _loading = false;
            }

            TitleSummary? summary = titles.FirstOrDefault(t => t.Title.TitleId == ProjectForms.Selected<Guid?>(_title, null));
            if (summary is null)
            {
                _list.ItemsSource = null;
                _titleFacts.Text = string.Empty;
                Message.Text = "The project has no titles yet. Add one on the Titles page first.";
                return;
            }

            List<Chapter> chapters = [.. snapshot.Chapters.Where(c => c.TitleId == summary.Title.TitleId).OrderBy(c => c.ChapterNumber)];
            _list.ItemsSource = chapters;
            _list.SelectedItem = chapters.FirstOrDefault(c => c.ChapterId == selectedChapter);
            if (_list.SelectedItem is null)
            {
                ClearForm();
            }

            _titleFacts.Text = $"{chapters.Count} chapter{(chapters.Count == 1 ? string.Empty : "s")}, duration {(summary.Duration is Timecode d ? d.ToString() : "unknown")}";
            ProjectForms.FillIssues(Issues, ChapterRules.Check(summary.Title, chapters, summary.Duration));
        }

        private static Control Row(Chapter chapter)
        {
            string thumbnail = chapter.Thumbnail is Timecode t ? $"   ·   thumbnail at {t}" : string.Empty;
            return new DockPanel
            {
                Margin = new Thickness(2),
                Children =
                {
                    new TextBlock { Text = chapter.ChapterNumber.ToString(CultureInfo.InvariantCulture), Width = 40, FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = chapter.Start.ToString(), Width = 110, FontFamily = new FontFamily("monospace") },
                    new TextBlock { Text = chapter.ChapterName + thumbnail },
                },
            };
        }

        private void ClearForm()
        {
            _list.SelectedItem = null;
            _number.Text = string.Empty;
            _name.Text = string.Empty;
            _start.Text = string.Empty;
            _thumbnail.Text = string.Empty;
        }

        private void ShowSelected()
        {
            if (_list.SelectedItem is not Chapter chapter)
            {
                return;
            }

            _number.Text = chapter.ChapterNumber.ToString(CultureInfo.InvariantCulture);
            _name.Text = chapter.ChapterName;
            _start.Text = chapter.Start.ToString();
            _thumbnail.Text = ProjectFormat.FormatTimecode(chapter.Thumbnail);
        }

        private (int? Number, string Name, Timecode Start, Timecode? Thumbnail) ReadForm()
        {
            List<ValidationIssue> problems = [];
            int? number = null;
            if (!string.IsNullOrWhiteSpace(_number.Text))
            {
                if (int.TryParse(_number.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int value) && value > 0)
                {
                    number = value;
                }
                else
                {
                    problems.Add(ValidationIssue.Error("chapter.number", "chapter", "the number must be a whole number from 1."));
                }
            }

            string name = (_name.Text ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                problems.Add(ValidationIssue.Error("chapter.name", "chapter", "give the chapter a name."));
            }

            if (!ProjectFormat.TryParseOptionalTimecode(_start.Text, out Timecode? start, out string? startError) || start is null)
            {
                problems.Add(ValidationIssue.Error("chapter.start", "chapter", $"Start: {startError ?? "enter where the chapter starts"}"));
            }

            if (!ProjectFormat.TryParseOptionalTimecode(_thumbnail.Text, out Timecode? thumbnail, out string? thumbnailError))
            {
                problems.Add(ValidationIssue.Error("chapter.thumbnail", "chapter", $"Thumbnail: {thumbnailError}"));
            }

            if (problems.Count > 0)
            {
                throw new StudioValidationException(problems);
            }

            return (number, name, start!.Value, thumbnail);
        }

        private void ShowWarnings(IReadOnlyList<ValidationIssue> warnings)
        {
            if (warnings.Count > 0)
            {
                ProjectForms.FillIssues(Issues, warnings);
            }
        }

        private async Task AddAsync()
        {
            if (ProjectForms.Selected<Guid?>(_title, null) is not Guid titleId)
            {
                Message.Text = "Pick the title first.";
                return;
            }

            await RunAsync(
                async () =>
                {
                    (int? number, string name, Timecode start, Timecode? thumbnail) = ReadForm();
                    (Chapter chapter, IReadOnlyList<ValidationIssue> warnings) = await Shell.Session.Projects.AddChapterAsync(Slug, titleId.ToString(), name, start, number, thumbnail, CancellationToken.None);
                    _list.SelectedItem = null;
                    await LoadAsync();
                    _list.SelectedItem = (_list.ItemsSource as IEnumerable<Chapter>)?.FirstOrDefault(c => c.ChapterId == chapter.ChapterId);
                    ShowWarnings(warnings);
                },
                $"Added the chapter \"{_name.Text?.Trim()}\".");
        }

        private async Task SaveAsync()
        {
            if (_list.SelectedItem is not Chapter selected)
            {
                Message.Text = "Select the chapter to change first.";
                return;
            }

            await RunAsync(
                async () =>
                {
                    (int? number, string name, Timecode start, Timecode? thumbnail) = ReadForm();
                    Chapter edited = selected with { ChapterNumber = number ?? selected.ChapterNumber, ChapterName = name, Start = start, Thumbnail = thumbnail };
                    (_, IReadOnlyList<ValidationIssue> warnings) = await Shell.Session.Projects.UpdateChapterAsync(Slug, edited, CancellationToken.None);
                    await LoadAsync();
                    ShowWarnings(warnings);
                },
                $"Saved chapter {selected.ChapterNumber}.");
        }

        private async Task DeleteAsync()
        {
            if (_list.SelectedItem is not Chapter selected)
            {
                Message.Text = "Select the chapter to delete first.";
                return;
            }

            if (!await Shell.ConfirmAsync("Delete chapter", $"Delete chapter {selected.ChapterNumber} \"{selected.ChapterName}\"? Later chapters are renumbered down by one."))
            {
                return;
            }

            await RunAsync(
                async () =>
                {
                    await Shell.Session.Projects.DeleteChapterAsync(Slug, selected.ChapterId, CancellationToken.None);
                    _list.SelectedItem = null;
                    await LoadAsync();
                },
                $"Deleted chapter {selected.ChapterNumber}.");
        }
    }
}
