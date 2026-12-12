using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Domain.Values;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>
    /// The project's titles with duration, segments and chapters; add a title from an asset and an in/out range, edit a
    /// title's details, delete a title (with its segments and chapters) after confirming.
    /// </summary>
    internal sealed class ProjectTitlesSection : ProjectSection
    {
        private readonly ListBox _list = new() { Name = "TitleList" };
        private readonly TextBox _name = ProjectForms.Box("TitleName", "Harbor Lights");
        private readonly ComboBox _kind = ProjectForms.Combo("TitleKind", ProjectForms.EnumChoices<TitleKind>());
        private readonly TextBox _number = ProjectForms.Box("TitleProductionNumber", "01");
        private readonly TextBox _year = ProjectForms.Box("TitleYear", "1998");
        private readonly ComboBox _asset = new() { Name = "TitleAsset", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        private readonly TextBox _in = ProjectForms.Box("TitleIn", "00:00:00.000");
        private readonly TextBox _out = ProjectForms.Box("TitleOut", "01:23:45.000 (empty: to the end)");
        private readonly CheckBox _playAll = new() { Name = "TitlePlayAll", Content = "Part of \"play all\"" };
        private readonly TextBox _notes = ProjectForms.Box("TitleNotes");
        private readonly TextBlock _segmentHint = ViewParts.Hint(string.Empty, "TitleSegmentHint");
        private IReadOnlyList<TitleSegment> _segments = [];

        /// <summary>Initializes a new instance of the <see cref="ProjectTitlesSection"/> class.</summary>
        public ProjectTitlesSection(IStudioShell shell, string slug)
            : base(shell, slug, "Titles")
        {
            _list.ItemTemplate = new FuncDataTemplate<TitleSummary>((summary, _) => summary is null ? new TextBlock() : Row(summary));
            _list.SelectionChanged += (_, _) => ShowSelected();
            Grid form = ProjectForms.Form(
                2,
                ("Name", _name),
                ("Kind", _kind),
                ("Production no.", _number),
                ("Year", _year),
                ("Source asset", _asset),
                ("Play all", _playAll),
                ("In", _in),
                ("Out", _out));
            Grid notes = ProjectForms.Form(1, ("Notes", _notes));
            StackPanel editor = new() { Spacing = 6, Margin = new Thickness(0, 8, 0, 0), Children = { form, notes, _segmentHint } };
            DockPanel content = new();
            DockPanel.SetDock(editor, Dock.Bottom);
            content.Children.Add(editor);
            content.Children.Add(_list);
            Layout(
                "Titles",
                content,
                ViewParts.ButtonStrip(
                    ViewParts.IconButton("TitleNew", "new", "New", (_, _) => ClearForm(), "Clear the form to add a new title"),
                    ViewParts.IconButton("TitleAdd", "titles", "Add", async (_, _) => await Start(AddAsync), "Add a title from the form"),
                    ViewParts.IconButton("TitleSave", "validate", "Save changes", async (_, _) => await Start(SaveAsync), "Save the selected title"),
                    ViewParts.IconButton("TitleDelete", "doctor", "Delete", async (_, _) => await Start(DeleteAsync), "Delete the selected title"),
                    ViewParts.IconButton("TitleRefresh", "projects", "Refresh", async (_, _) => await RefreshAsync())));
        }

        /// <summary>Gets the title list (tests).</summary>
        public ListBox List => _list;

        /// <inheritdoc />
        protected override async Task LoadAsync()
        {
            Guid? selected = (_list.SelectedItem as TitleSummary)?.Title.TitleId;
            ProjectSnapshot snapshot = await Shell.Session.Projects.GetSnapshotAsync(Slug, CancellationToken.None);
            IReadOnlyList<TitleSummary> titles = await Shell.Session.Projects.ListTitlesAsync(Slug, CancellationToken.None);
            List<Choice<Guid?>> assets = [new Choice<Guid?>(null, "(no segment yet)"), .. snapshot.Assets.OrderBy(a => a.DisplayName, StringComparer.OrdinalIgnoreCase).Select(a => new Choice<Guid?>(a.AssetId, $"{a.DisplayName} ({a.AssetKind})"))];
            _asset.ItemsSource = assets;
            _segments = snapshot.Segments;
            _list.ItemsSource = titles;
            _list.SelectedItem = titles.FirstOrDefault(t => t.Title.TitleId == selected);
            if (_list.SelectedItem is null)
            {
                ClearForm();
            }

            if (titles.Count == 0)
            {
                Message.Text = "No titles yet. Fill in the form below and click Add.";
            }
        }

        private static Control Row(TitleSummary summary)
        {
            Title title = summary.Title;
            List<string> facts = [ProjectForms.Spaced(title.TitleKind.ToString())];
            if (!string.IsNullOrEmpty(title.ProductionNumber))
            {
                facts.Add($"no. {title.ProductionNumber}");
            }

            if (title.ReleaseYear is int year)
            {
                facts.Add(year.ToString(CultureInfo.InvariantCulture));
            }

            facts.Add(summary.Duration is Timecode duration ? $"duration {duration}" : "duration unknown");
            facts.Add(Count(summary.SegmentCount, "segment"));
            facts.Add(Count(summary.ChapterCount, "chapter"));
            if (title.IsInPlayAll)
            {
                facts.Add("play all");
            }

            return new StackPanel
            {
                Margin = new Thickness(2),
                Children =
                {
                    new TextBlock { Text = $"{title.SortOrder}. {title.DisplayName}", FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = string.Join("   ·   ", facts), FontSize = 11, Opacity = 0.75 },
                },
            };
        }

        private static string Count(int count, string noun) => $"{count} {noun}{(count == 1 ? string.Empty : "s")}";

        private void ClearForm()
        {
            _list.SelectedItem = null;
            _name.Text = string.Empty;
            ProjectForms.Select(_kind, TitleKind.Feature);
            _number.Text = string.Empty;
            _year.Text = string.Empty;
            _asset.SelectedIndex = 0;
            _in.Text = string.Empty;
            _out.Text = string.Empty;
            _playAll.IsChecked = false;
            _notes.Text = string.Empty;
            SetSegmentFieldsEnabled(true);
            _segmentHint.Text = "A new title gets one segment: the source asset from In to Out (empty Out: the duration is known after probing).";
        }

        private void ShowSelected()
        {
            if (_list.SelectedItem is not TitleSummary summary)
            {
                return;
            }

            Title title = summary.Title;
            _name.Text = title.DisplayName;
            ProjectForms.Select(_kind, title.TitleKind);
            _number.Text = title.ProductionNumber ?? string.Empty;
            _year.Text = title.ReleaseYear?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            _playAll.IsChecked = title.IsInPlayAll;
            _notes.Text = title.Notes ?? string.Empty;
            TitleSegment? first = _segments.Where(s => s.TitleId == title.TitleId).OrderBy(s => s.SortOrder).FirstOrDefault();
            ProjectForms.Select(_asset, first?.AssetId);
            _in.Text = ProjectFormat.FormatTimecode(first?.SourceStart);
            _out.Text = ProjectFormat.FormatTimecode(first?.SourceEnd);
            SetSegmentFieldsEnabled(false);
            _segmentHint.Text = summary.SegmentCount > 1
                ? $"This title has {summary.SegmentCount} segments; the first is shown. Segments are set when a title is added (or with bdmaker)."
                : "Segments are set when a title is added (or with bdmaker); Save changes stores the name, kind, number, year, play-all and notes.";
        }

        private void SetSegmentFieldsEnabled(bool enabled)
        {
            _asset.IsEnabled = enabled;
            _in.IsEnabled = enabled;
            _out.IsEnabled = enabled;
        }

        private List<ValidationIssue> ReadCommonFields(out int? year)
        {
            List<ValidationIssue> problems = [];
            year = null;
            if (string.IsNullOrWhiteSpace(_name.Text))
            {
                problems.Add(ValidationIssue.Error("title.display-name", "title", "give the title a name."));
            }

            if (!string.IsNullOrWhiteSpace(_year.Text))
            {
                if (int.TryParse(_year.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int value) && value is >= 1800 and <= 2200)
                {
                    year = value;
                }
                else
                {
                    problems.Add(ValidationIssue.Error("title.year", "title", "the year is not a year."));
                }
            }

            return problems;
        }

        private async Task AddAsync()
        {
            await RunAsync(
                async () =>
                {
                    List<ValidationIssue> problems = ReadCommonFields(out int? year);
                    Guid? assetId = ProjectForms.Selected<Guid?>(_asset, null);
                    if (!ProjectFormat.TryParseOptionalTimecode(_in.Text, out Timecode? start, out string? inError))
                    {
                        problems.Add(ValidationIssue.Error("segment.in", "title", $"In: {inError}"));
                    }

                    if (!ProjectFormat.TryParseOptionalTimecode(_out.Text, out Timecode? end, out string? outError))
                    {
                        problems.Add(ValidationIssue.Error("segment.out", "title", $"Out: {outError}"));
                    }

                    if (assetId is null && (start is not null || end is not null))
                    {
                        problems.Add(ValidationIssue.Error("segment.asset", "title", "pick the source asset the In and Out times belong to."));
                    }

                    if (problems.Count > 0)
                    {
                        throw new StudioValidationException(problems);
                    }

                    TitleSummary added = await Shell.Session.Projects.AddTitleAsync(
                        Slug,
                        new NewTitleRequest
                        {
                            DisplayName = _name.Text!.Trim(),
                            TitleKind = ProjectForms.Selected(_kind, TitleKind.Feature),
                            ProductionNumber = string.IsNullOrWhiteSpace(_number.Text) ? null : _number.Text.Trim(),
                            ReleaseYear = year,
                            Asset = assetId?.ToString(),
                            SourceStart = start,
                            SourceEnd = end,
                        },
                        CancellationToken.None);
                    if (_playAll.IsChecked == true || !string.IsNullOrWhiteSpace(_notes.Text))
                    {
                        await Shell.Session.Projects.UpdateTitleAsync(Slug, added.Title with { IsInPlayAll = _playAll.IsChecked == true, Notes = NullIfEmpty(_notes.Text) }, CancellationToken.None);
                    }

                    _list.SelectedItem = null;
                    await LoadAsync();
                    _list.SelectedItem = (_list.ItemsSource as IEnumerable<TitleSummary>)?.FirstOrDefault(t => t.Title.TitleId == added.Title.TitleId);
                },
                $"Added the title \"{_name.Text?.Trim()}\".");
        }

        private async Task SaveAsync()
        {
            if (_list.SelectedItem is not TitleSummary summary)
            {
                Message.Text = "Select the title to change first.";
                return;
            }

            await RunAsync(
                async () =>
                {
                    List<ValidationIssue> problems = ReadCommonFields(out int? year);
                    if (problems.Count > 0)
                    {
                        throw new StudioValidationException(problems);
                    }

                    Title edited = summary.Title with
                    {
                        DisplayName = _name.Text!.Trim(),
                        TitleKind = ProjectForms.Selected(_kind, summary.Title.TitleKind),
                        ProductionNumber = NullIfEmpty(_number.Text),
                        ReleaseYear = year,
                        IsInPlayAll = _playAll.IsChecked == true,
                        Notes = NullIfEmpty(_notes.Text),
                    };
                    await Shell.Session.Projects.UpdateTitleAsync(Slug, edited, CancellationToken.None);
                    await LoadAsync();
                },
                $"Saved the title \"{_name.Text?.Trim()}\".");
        }

        private async Task DeleteAsync()
        {
            if (_list.SelectedItem is not TitleSummary summary)
            {
                Message.Text = "Select the title to delete first.";
                return;
            }

            Title title = summary.Title;
            if (!await Shell.ConfirmAsync("Delete title", $"Delete the title \"{title.DisplayName}\" with its {Count(summary.SegmentCount, "segment")} and {Count(summary.ChapterCount, "chapter")}? The source files are not touched."))
            {
                return;
            }

            await RunAsync(
                async () =>
                {
                    await Shell.Session.Projects.DeleteTitleAsync(Slug, title.TitleId, title.RowVersion, CancellationToken.None);
                    _list.SelectedItem = null;
                    await LoadAsync();
                },
                $"Deleted the title \"{title.DisplayName}\".");
        }

        private static string? NullIfEmpty(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
