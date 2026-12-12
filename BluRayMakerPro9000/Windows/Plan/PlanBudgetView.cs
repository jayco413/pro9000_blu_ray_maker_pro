using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using BluRayMakerPro9000.AppSupport.Budget;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>
    /// The capacity budget of a disc plan (<see cref="DiscBudgetCalculator"/>): every title and menu with its size, the
    /// totals, a capacity bar and the problems. Only file sizes are read.
    /// </summary>
    internal sealed class PlanBudgetView : UserControl
    {
        private readonly IStudioShell _shell;
        private readonly string _planPath;
        private readonly PlanFolderMemory _memory;
        private readonly FolderRow _clips;
        private readonly FolderRow _built;
        private readonly TextBlock _message = ViewParts.Hint(string.Empty, "BudgetMessage");
        private readonly StackPanel _report = new() { Name = "BudgetReport", Spacing = 2 };
        private readonly CapacityBar _bar = new();
        private bool _asked;
        private int _run;

        /// <summary>Initializes a new instance of the <see cref="PlanBudgetView"/> class.</summary>
        public PlanBudgetView(IStudioShell shell, string planPath, PlanFolderMemory memory)
        {
            _shell = shell;
            _planPath = planPath;
            _memory = memory;
            _clips = new FolderRow("BudgetClips", "Clips folder", ChooseClipsAsync);
            _built = new FolderRow("BudgetBuilt", "Built disc (optional)", ChooseBuiltAsync, ClearBuilt);

            StackPanel top = new() { Margin = new Thickness(12, 10, 12, 4), Children = { _clips, _built, _message } };
            DockPanel content = new();
            DockPanel.SetDock(top, Dock.Top);
            content.Children.Add(top);
            content.Children.Add(new ScrollViewer { Content = _report, Padding = new Thickness(12, 4, 12, 12) });
            Content = ViewParts.Body(
                content,
                ViewParts.ButtonStrip(ViewParts.IconButton("BudgetRefresh", "budget", "Recalculate", async (_, _) => await RefreshAsync(), "Measure the clips again")));
            AttachedToVisualTree += async (_, _) => await RefreshAsync();
        }

        /// <summary>Gets the last budget, or null.</summary>
        public DiscBudget? Budget { get; private set; }

        /// <summary>Gets the capacity bar.</summary>
        public CapacityBar Bar => _bar;

        /// <summary>Gets the message line.</summary>
        public string Message => _message.Text ?? string.Empty;

        /// <summary>The usage sentence: used of usable, the capacity and margin, and what is left or over.</summary>
        public static string UsageLine(DiscBudget budget)
        {
            ArgumentNullException.ThrowIfNull(budget);
            string left = budget.IsOverBudget
                ? $"OVER BUDGET by {DiscSizeFormatter.FormatGigabytes(budget.OverBudgetBytes)}"
                : $"{DiscSizeFormatter.FormatGigabytes(budget.RemainingBytes)} left";
            return $"Used {DiscSizeFormatter.FormatGigabytes(budget.UsedBytes)} of {DiscSizeFormatter.FormatGigabytes(budget.UsableBytes)} usable "
                + $"(capacity {DiscSizeFormatter.FormatGigabytes(budget.CapacityBytes)}, safety margin {DiscSizeFormatter.FormatGigabytes(budget.SafetyMarginBytes)}); {left}.";
        }

        /// <summary>Measures again.</summary>
        public async Task RefreshAsync()
        {
            int run = ++_run;
            PlanDocument? document = PlanDocument.TryLoad(_planPath, out string? error);
            if (document is null)
            {
                ShowMessage(error ?? "The plan could not be read.", ViewParts.FailedBrush);
                return;
            }

            PlanFolders folders = _memory.Get(document.FilePath);
            string? clips = folders.ClipsFolder is string remembered && Directory.Exists(remembered) ? remembered : null;
            clips ??= ClipsFolderFinder.Find(document.Plan, document.Directory);
            if (clips is null && !_asked)
            {
                _asked = true;
                clips = await _shell.PickFolderAsync("Choose the clips folder (the tsMuxeR outputs <clip>_bd)");
                if (run != _run)
                {
                    return;
                }
            }

            if (clips is not null && !string.Equals(clips, folders.ClipsFolder, StringComparison.OrdinalIgnoreCase))
            {
                _memory.Update(document.FilePath, f => f with { ClipsFolder = clips });
            }

            _clips.Show(clips);
            _built.Show(folders.BuiltDiscFolder, "(none: the plan is estimated)");
            if (clips is null)
            {
                _report.Children.Clear();
                Budget = null;
                ShowMessage("Choose the clips folder (the tsMuxeR outputs) to measure the titles.", ViewParts.WarningBrush);
                return;
            }

            ShowMessage("Measuring...", null);
            DiscBudget budget;
            try
            {
                DiscBudgetOptions options = new(clips, document.Directory, folders.BuiltDiscFolder);
                budget = await Task.Run(() => new DiscBudgetCalculator(new SystemStudioFileSystem()).Calculate(document.Plan, options));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                if (run != _run)
                {
                    return;
                }

                Budget = null;
                _report.Children.Clear();
                ShowMessage($"The budget could not be calculated: {ex.Message}", ViewParts.FailedBrush);
                return;
            }

            if (run != _run)
            {
                // A newer calculation started while this one ran; it shows its own result.
                return;
            }

            Budget = budget;
            ShowBudget(budget);
            ShowMessage(budget.IsComplete ? "Every title clip was found and every menu was sized." : "Some sizes are unknown; see the problems below.",
                budget.IsComplete ? null : ViewParts.WarningBrush);
            _shell.SetStatus($"Budget {StudioWindows.PlanLabel(_planPath)}: {UsageLine(budget)}");
        }

        private void ShowMessage(string text, IBrush? brush)
        {
            _message.Text = text;
            _message.Foreground = brush ?? new SolidColorBrush(Color.Parse("#FF5A6478"));
        }

        private void ShowBudget(DiscBudget budget)
        {
            _report.Children.Clear();
            _report.Children.Add(Section("Titles"));
            foreach (TitleBudgetItem title in budget.Titles)
            {
                _report.Children.Add(Row($"Title {title.Number}: {title.Label}", title.Bytes, title.Source, $"clip {title.Clip}"));
            }

            _report.Children.Add(Section("Menus"));
            foreach (MenuBudgetItem menu in budget.Menus)
            {
                _report.Children.Add(Row($"Menu {menu.Index}: {menu.Id}", menu.Bytes, menu.Source, menu.Detail));
            }

            _report.Children.Add(Section("Totals"));
            _report.Children.Add(Total("Titles", budget.TitleBytes));
            _report.Children.Add(Total("Menus", budget.MenuBytes));
            _report.Children.Add(Total("Reserve (file system, navigation)", budget.ReserveBytes));
            _report.Children.Add(Total("Planned", budget.PlannedBytes));
            if (budget.MeasuredBytes is long measured)
            {
                _report.Children.Add(Total("Built disc (measured)", measured));
            }

            _bar.Show(budget.UsedBytes, budget.UsableBytes, budget.CapacityBytes);
            _bar.Margin = new Thickness(0, 10, 0, 4);
            _report.Children.Add(_bar);
            TextBlock usage = new() { Name = "BudgetUsage", Text = UsageLine(budget), TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
            _report.Children.Add(usage);
            if (budget.IsOverBudget)
            {
                _report.Children.Add(new TextBlock
                {
                    Name = "BudgetOver",
                    Text = budget.ExceedsCapacity
                        ? "The disc does not fit: the used bytes exceed the capacity. Remove or re-encode something."
                        : "Over budget: the used bytes eat into the safety margin. Remove or re-encode something.",
                    Foreground = ViewParts.FailedBrush,
                    FontWeight = FontWeight.Bold,
                    TextWrapping = TextWrapping.Wrap,
                });
            }

            if (budget.Problems.Count > 0)
            {
                _report.Children.Add(Section($"Problems ({budget.Problems.Count})"));
                foreach (string problem in budget.Problems)
                {
                    _report.Children.Add(new SelectableTextBlock { Text = problem, TextWrapping = TextWrapping.Wrap, Foreground = ViewParts.WarningBrush });
                }
            }
        }

        private static TextBlock Section(string text) => new() { Text = text, FontWeight = FontWeight.Bold, FontSize = 14, Margin = new Thickness(0, 10, 0, 2) };

        private static Control Row(string label, long bytes, BudgetSizeSource source, string detail)
        {
            TextBlock name = new() { Text = label, Width = 260, TextTrimming = TextTrimming.CharacterEllipsis };
            TextBlock size = new()
            {
                Text = source == BudgetSizeSource.Unknown ? "unknown" : DiscSizeFormatter.FormatGigabytes(bytes),
                Width = 90,
                TextAlignment = TextAlignment.Right,
                Foreground = source == BudgetSizeSource.Unknown ? ViewParts.WarningBrush : null,
            };
            ToolTip.SetTip(size, DiscSizeFormatter.FormatBytes(bytes));
            TextBlock how = new() { Text = $"  {source.ToString().ToLowerInvariant()}: {detail}", Opacity = 0.7, TextTrimming = TextTrimming.CharacterEllipsis };
            ToolTip.SetTip(how, detail);
            return new DockPanel { Children = { name, size, how } };
        }

        private static Control Total(string label, long bytes)
        {
            TextBlock name = new() { Text = label, Width = 260 };
            TextBlock size = new() { Text = DiscSizeFormatter.FormatGigabytes(bytes), Width = 90, TextAlignment = TextAlignment.Right, FontWeight = FontWeight.SemiBold };
            TextBlock exact = new() { Text = $"  {DiscSizeFormatter.FormatBytes(bytes)}", Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };
            return new DockPanel { Children = { name, size, exact } };
        }

        private async Task ChooseClipsAsync()
        {
            string? folder = await _shell.PickFolderAsync("Choose the clips folder (the tsMuxeR outputs <clip>_bd)");
            if (folder is not null)
            {
                _memory.Update(Path.GetFullPath(_planPath), f => f with { ClipsFolder = folder });
                await RefreshAsync();
            }
        }

        private async Task ChooseBuiltAsync()
        {
            string? folder = await _shell.PickFolderAsync("Choose a built disc folder to measure");
            if (folder is not null)
            {
                _memory.Update(Path.GetFullPath(_planPath), f => f with { BuiltDiscFolder = folder });
                await RefreshAsync();
            }
        }

        private void ClearBuilt()
        {
            _memory.Update(Path.GetFullPath(_planPath), f => f with { BuiltDiscFolder = null });
            _ = RefreshAsync();
        }
    }
}
