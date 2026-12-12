using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using BluRayMakerPro9000.AppSupport.Services;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Domain.Validation;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>
    /// The project's assets: kind, path, size and probe summary. Adding a file records its path and metadata only; the
    /// file is never copied, moved, opened for writing or modified. Deleting removes the record, never the file, and is
    /// refused while a title, track or menu still uses the asset (the users are shown before asking).
    /// </summary>
    internal sealed class ProjectAssetsSection : ProjectSection
    {
        private readonly ListBox _list = new() { Name = "AssetList" };
        private readonly TextBox _label = ProjectForms.Box("AssetLabel");
        private readonly ComboBox _rights = ProjectForms.Combo("AssetRights", ProjectForms.EnumChoices<RightsStatus>());
        private readonly TextBox _rightsNote = ProjectForms.Box("AssetRightsNote");
        private readonly TextBox _notes = ProjectForms.Box("AssetNotes");
        private readonly ComboBox _newKind = ProjectForms.Combo("AssetNewKind", new[] { new Choice<AssetKind?>(null, "Guess from the file name") }.Concat(ProjectForms.EnumChoices<AssetKind>().Select(c => new Choice<AssetKind?>(c.Value, c.Label))));
        private readonly SelectableTextBlock _details = new() { Name = "AssetDetails", TextWrapping = TextWrapping.Wrap };
        private ProjectSnapshot? _snapshot;

        /// <summary>Initializes a new instance of the <see cref="ProjectAssetsSection"/> class.</summary>
        public ProjectAssetsSection(IStudioShell shell, string slug)
            : base(shell, slug, "Assets")
        {
            _list.ItemTemplate = new FuncDataTemplate<Asset>((asset, _) => asset is null ? new TextBlock() : Row(asset));
            _list.SelectionChanged += (_, _) => ShowSelected();
            Grid form = ProjectForms.Form(2, ("Label", _label), ("Rights", _rights), ("Rights note", _rightsNote), ("Notes", _notes));
            Grid adding = ProjectForms.Form(1, ("Kind of new files", _newKind));
            StackPanel editor = new() { Spacing = 6, Margin = new Thickness(0, 8, 0, 0), Children = { _details, form, adding } };
            DockPanel content = new();
            DockPanel.SetDock(editor, Dock.Bottom);
            content.Children.Add(editor);
            content.Children.Add(_list);
            Layout(
                "Assets",
                content,
                ViewParts.ButtonStrip(
                    ViewParts.IconButton("AssetAdd", "assets", "Add file...", async (_, _) => await Start(PickAndAddAsync), "Record a media file's path (the file is not copied or changed)"),
                    ViewParts.IconButton("AssetSave", "validate", "Save changes", async (_, _) => await Start(SaveAsync), "Save the selected asset's label, rights and notes"),
                    ViewParts.IconButton("AssetDelete", "doctor", "Delete", async (_, _) => await Start(DeleteAsync), "Remove the selected asset record (never the file)"),
                    ViewParts.IconButton("AssetRefresh", "projects", "Refresh", async (_, _) => await RefreshAsync())));
        }

        /// <summary>Gets the asset list (tests).</summary>
        public ListBox List => _list;

        /// <summary>
        /// Records a file as an asset of the project (the picker calls this; tests call it directly). Only the path, size
        /// and last write time are read.
        /// </summary>
        public Task AddFileAsync(string path)
        {
            return Start(() => RunAsync(
                async () =>
                {
                    AssetKind kind = ProjectForms.Selected<AssetKind?>(_newKind, null) ?? ProjectFormat.GuessAssetKind(path);
                    Asset added = await Shell.Session.Projects.AddAssetAsync(Slug, kind, path, null, RightsStatus.Unknown, null, CancellationToken.None);
                    await LoadAsync();
                    _list.SelectedItem = (_list.ItemsSource as IEnumerable<Asset>)?.FirstOrDefault(a => a.AssetId == added.AssetId);
                },
                $"Added {Path.GetFileName(path)}."));
        }

        /// <summary>Lists what still uses an asset: title segments, tracks, menus, pages and menu elements.</summary>
        public static IReadOnlyList<string> UsersOf(ProjectSnapshot snapshot, Guid assetId)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            string TitleName(Guid id) => snapshot.Titles.FirstOrDefault(t => t.TitleId == id)?.DisplayName ?? id.ToString();
            string MenuName(Guid id) => snapshot.Menus.FirstOrDefault(m => m.MenuId == id)?.MenuName ?? id.ToString();
            List<string> users = [];
            users.AddRange(snapshot.Segments.Where(s => s.AssetId == assetId).Select(s => $"title \"{TitleName(s.TitleId)}\""));
            users.AddRange(snapshot.AudioTracks.Where(a => a.AssetId == assetId).Select(a => $"an audio track of \"{TitleName(a.TitleId)}\""));
            users.AddRange(snapshot.SubtitleTracks.Where(s => s.AssetId == assetId).Select(s => $"a subtitle track of \"{TitleName(s.TitleId)}\""));
            users.AddRange(snapshot.Menus.Where(m => m.BackgroundAssetId == assetId || m.MusicAssetId == assetId).Select(m => $"menu \"{m.MenuName}\""));
            users.AddRange(snapshot.MenuPages.Where(p => p.BackgroundAssetId == assetId).Select(p => $"page \"{p.PageName}\" of menu \"{MenuName(p.MenuId)}\""));
            users.AddRange(snapshot.MenuElements
                .Where(e => e.NormalAssetId == assetId || e.SelectedAssetId == assetId || e.ActivatedAssetId == assetId)
                .Select(e => $"menu element \"{e.ElementName}\""));
            return [.. users.Distinct()];
        }

        /// <inheritdoc />
        protected override async Task LoadAsync()
        {
            Guid? selected = (_list.SelectedItem as Asset)?.AssetId;
            _snapshot = await Shell.Session.Projects.GetSnapshotAsync(Slug, CancellationToken.None);
            List<Asset> assets = [.. _snapshot.Assets.OrderBy(a => a.AssetKind).ThenBy(a => a.DisplayName, StringComparer.OrdinalIgnoreCase)];
            _list.ItemsSource = assets;
            _list.SelectedItem = assets.FirstOrDefault(a => a.AssetId == selected);
            if (_list.SelectedItem is null)
            {
                ShowSelected();
            }

            if (assets.Count == 0)
            {
                Message.Text = "No assets yet. Click Add file... to record a media file (it stays where it is).";
            }
        }

        private static Control Row(Asset asset)
        {
            List<string> facts = [ProjectForms.Spaced(asset.AssetKind.ToString())];
            if (asset.SizeBytes is long size)
            {
                facts.Add(ProjectFormat.FormatSize(size));
            }

            string probe = ProjectFormat.DescribeProbe(asset.ProbeJson);
            facts.Add(probe.Length > 0 ? probe : "not probed");
            if (asset.IsReadOnlySource)
            {
                facts.Add("read-only source");
            }

            return new StackPanel
            {
                Margin = new Thickness(2),
                Children =
                {
                    new TextBlock { Text = asset.DisplayName, FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = string.Join("   ·   ", facts), FontSize = 11, Opacity = 0.75 },
                    new TextBlock { Text = asset.SourcePath ?? (asset.Content is null ? "(no file)" : $"stored in the database ({asset.ContentType})"), FontSize = 11, Opacity = 0.6, TextTrimming = TextTrimming.PathSegmentEllipsis },
                },
            };
        }

        private void ShowSelected()
        {
            if (_list.SelectedItem is not Asset asset || _snapshot is null)
            {
                _label.Text = string.Empty;
                _rightsNote.Text = string.Empty;
                _notes.Text = string.Empty;
                _rights.SelectedIndex = 0;
                _details.Text = "Select an asset to edit its label, rights and notes.";
                return;
            }

            _label.Text = asset.DisplayName;
            ProjectForms.Select(_rights, asset.RightsStatus);
            _rightsNote.Text = asset.RightsNote ?? string.Empty;
            _notes.Text = asset.Notes ?? string.Empty;
            IReadOnlyList<string> users = UsersOf(_snapshot, asset.AssetId);
            string probe = ProjectFormat.DescribeProbe(asset.ProbeJson);
            _details.Text = $"{asset.SourcePath}\n{(probe.Length > 0 ? $"Probe: {probe}. " : string.Empty)}"
                + (users.Count == 0 ? "Not used by any title or menu." : $"Used by {string.Join(", ", users)}.");
        }

        private async Task PickAndAddAsync()
        {
            string? path = await Shell.PickOpenFileAsync("Add a media file", "Media files", "*.mkv", "*.mp4", "*.mov", "*.m2ts", "*.ts", "*.mpg", "*.wav", "*.flac", "*.ac3", "*.srt", "*.sup", "*.png", "*.jpg", "*.jpeg", "*.ttf", "*.otf");
            if (path is not null)
            {
                await AddFileAsync(path);
            }
        }

        private async Task SaveAsync()
        {
            if (_list.SelectedItem is not Asset asset)
            {
                Message.Text = "Select the asset to change first.";
                return;
            }

            await RunAsync(
                async () =>
                {
                    if (string.IsNullOrWhiteSpace(_label.Text))
                    {
                        throw new StudioValidationException([ValidationIssue.Error("asset.display-name", "asset", "give the asset a label.")]);
                    }

                    Asset edited = asset with
                    {
                        DisplayName = _label.Text.Trim(),
                        RightsStatus = ProjectForms.Selected(_rights, asset.RightsStatus),
                        RightsNote = string.IsNullOrWhiteSpace(_rightsNote.Text) ? null : _rightsNote.Text.Trim(),
                        Notes = string.IsNullOrWhiteSpace(_notes.Text) ? null : _notes.Text.Trim(),
                    };
                    await Shell.Session.Projects.UpdateAssetAsync(Slug, edited, CancellationToken.None);
                    await LoadAsync();
                },
                $"Saved the asset \"{_label.Text?.Trim()}\".");
        }

        private async Task DeleteAsync()
        {
            if (_list.SelectedItem is not Asset asset || _snapshot is null)
            {
                Message.Text = "Select the asset to delete first.";
                return;
            }

            IReadOnlyList<string> users = UsersOf(_snapshot, asset.AssetId);
            if (users.Count > 0)
            {
                Message.Text = $"\"{asset.DisplayName}\" is still used by {string.Join(", ", users)}. Remove those references first.";
                return;
            }

            if (!await Shell.ConfirmAsync("Delete asset", $"Remove the asset \"{asset.DisplayName}\" from the project? The file itself is not touched."))
            {
                return;
            }

            await RunAsync(
                async () =>
                {
                    await Shell.Session.Projects.DeleteAssetAsync(Slug, asset.AssetId, asset.RowVersion, CancellationToken.None);
                    _list.SelectedItem = null;
                    await LoadAsync();
                },
                $"Removed the asset \"{asset.DisplayName}\".");
        }
    }
}
