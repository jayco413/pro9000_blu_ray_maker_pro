using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using BluRayMakerPro9000.AppSupport.Diagnostics;
using BluRayMakerPro9000.Shell;

namespace BluRayMakerPro9000.Windows
{
    /// <summary>Runs the doctor (settings, tools, workspace, database) and lists every check.</summary>
    internal sealed class DoctorView : UserControl
    {
        private readonly IStudioShell _shell;
        private readonly StackPanel _checks = new() { Spacing = 4, Margin = new Thickness(12) };
        private readonly TextBlock _summary = ViewParts.Hint("Checking...", "DoctorSummary");

        /// <summary>Initializes a new instance of the <see cref="DoctorView"/> class.</summary>
        public DoctorView(IStudioShell shell)
        {
            _shell = shell;
            _summary.Margin = new Thickness(12, 10, 12, 0);
            DockPanel content = new();
            DockPanel.SetDock(_summary, Dock.Top);
            content.Children.Add(_summary);
            content.Children.Add(new ScrollViewer { Content = _checks });
            Content = ViewParts.Body(content, ViewParts.ButtonStrip(ViewParts.IconButton("DoctorRun", "doctor", "Check again", async (_, _) => await RunAsync())));
            AttachedToVisualTree += async (_, _) => await RunAsync();
        }

        private async Task RunAsync()
        {
            _checks.Children.Clear();
            StudioDoctor? doctor = _shell.Session.CreateDoctor();
            if (doctor is null)
            {
                _summary.Text = $"The settings did not load: {_shell.Session.LoadError}";
                return;
            }

            _summary.Text = "Checking...";
            DoctorReport report = await doctor.RunAsync(CancellationToken.None);
            foreach (DoctorCheck check in report.Checks)
            {
                (string word, Avalonia.Media.IBrush brush) = check.Status switch
                {
                    DoctorStatus.Ok => ("OK", ViewParts.OkBrush),
                    DoctorStatus.Warning => ("WARNING", ViewParts.WarningBrush),
                    _ => ("FAILED", ViewParts.FailedBrush),
                };
                _checks.Children.Add(new DockPanel
                {
                    Children =
                    {
                        ViewParts.StatusWord(word, brush),
                        new TextBlock { Text = check.Name, FontWeight = Avalonia.Media.FontWeight.SemiBold, Width = 190, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis },
                        new SelectableTextBlock { Text = check.Detail, TextWrapping = Avalonia.Media.TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Top },
                    },
                });
            }

            int failed = report.Checks.Count(c => c.Status == DoctorStatus.Failed);
            int warnings = report.Checks.Count(c => c.Status == DoctorStatus.Warning);
            _summary.Text = failed == 0 && warnings == 0
                ? $"All {report.Checks.Count} checks passed."
                : $"{report.Checks.Count} checks: {failed} failed, {warnings} warning{(warnings == 1 ? string.Empty : "s")}.";
            _shell.SetStatus($"Doctor: {_summary.Text}");
        }
    }
}
