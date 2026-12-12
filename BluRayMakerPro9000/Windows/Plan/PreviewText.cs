using System.Globalization;
using System.Text;
using BluRayMakerPro9000.Authoring.Navigation;
using BluRayMakerPro9000.Authoring.Production;
using BluRayMakerPro9000.Authoring.Simulation;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>The words of the preview window: log lines, the state summary and the title card.</summary>
    internal static class PreviewText
    {
        /// <summary>The log lines of one step: the trigger, then each event, or why nothing happened.</summary>
        public static IReadOnlyList<string> StepLines(NavigationStep step)
        {
            ArgumentNullException.ThrowIfNull(step);
            List<string> lines = [step.Trigger];
            if (step.NoOpReason is string reason)
            {
                lines.Add($"    nothing happened: {reason}");
            }
            else
            {
                lines.AddRange(step.Events.Select(e => $"    {e.Description}"));
            }

            return lines;
        }

        /// <summary>The title card: "Playing title N: label, chapter C, audio A, subtitles S".</summary>
        public static string PlayingCard(PlaybackState playback)
        {
            ArgumentNullException.ThrowIfNull(playback);
            string audio = playback.AudioStream is int a ? a.ToString(CultureInfo.InvariantCulture) : "none";
            string subtitles = playback.SubtitleStream is int s ? s.ToString(CultureInfo.InvariantCulture) : "off";
            return $"Playing title {playback.TitleNumber}: {playback.TitleLabel}, chapter {playback.StartChapter}, audio {audio}, subtitles {subtitles}";
        }

        /// <summary>Where the player is: mode, menu, page and selected button, or the title.</summary>
        public static string Where(PlanNavigator navigator)
        {
            ArgumentNullException.ThrowIfNull(navigator);
            NavigatorSnapshot state = navigator.State;
            switch (state.Mode)
            {
                case PlayerMode.Menu:
                    string selected = state.SelectedButtonId is int id ? $"{id} ({ButtonName(navigator.CurrentPage, id)})" : "none";
                    return $"Menu {state.MenuId} (index {state.MenuIndex}), page {state.PageId}, selected button {selected}";
                case PlayerMode.Title when state.Playback is PlaybackState playback:
                    string inFilm = playback.InFilmSelectedButton is int button
                        ? $"; in-film menu button {button}{(playback.InFilmHintVisible ? " (hint showing)" : string.Empty)}"
                        : string.Empty;
                    return PlayingCard(playback) + inFilm;
                case PlayerMode.Stopped:
                    return "The player is stopped (Top Menu starts the disc menu again).";
                default:
                    return "Not started.";
            }
        }

        /// <summary>The registers the compiled navigation uses, and the player status registers that matter.</summary>
        public static string Registers(PlanNavigator navigator)
        {
            ArgumentNullException.ThrowIfNull(navigator);
            StringBuilder text = new();
            text.Append(CultureInfo.InvariantCulture, $"GPR{NavigationRegisters.AudioChoice} audio choice {navigator.GetRegister(NavigationRegisters.AudioChoice)}");
            text.Append(CultureInfo.InvariantCulture, $", GPR{NavigationRegisters.SubtitleChoice} subtitle choice {navigator.GetRegister(NavigationRegisters.SubtitleChoice)}");
            text.Append(CultureInfo.InvariantCulture, $", GPR{NavigationRegisters.ReturnMenu} return menu {navigator.GetRegister(NavigationRegisters.ReturnMenu)}");
            text.Append(CultureInfo.InvariantCulture, $", GPR{NavigationRegisters.ReturnButton} return button {Button(navigator.GetRegister(NavigationRegisters.ReturnButton))}");
            text.Append(CultureInfo.InvariantCulture, $", GPR{NavigationRegisters.PlayAll} play all {navigator.GetRegister(NavigationRegisters.PlayAll)}");
            text.Append(CultureInfo.InvariantCulture, $", GPR{NavigationRegisters.ResumePage} resume page {navigator.GetRegister(NavigationRegisters.ResumePage)}");
            text.AppendLine();
            text.Append(CultureInfo.InvariantCulture, $"PSR1 audio {navigator.GetPlayerStatusRegister(1)}");
            text.Append(CultureInfo.InvariantCulture, $", PSR2 subtitles 0x{navigator.GetPlayerStatusRegister(2):X8}");
            text.Append(CultureInfo.InvariantCulture, $", PSR4 title {navigator.GetPlayerStatusRegister(4)}");
            text.Append(CultureInfo.InvariantCulture, $", PSR10 button {Button(navigator.GetPlayerStatusRegister(10))}");
            text.Append(CultureInfo.InvariantCulture, $", PSR11 page {navigator.GetPlayerStatusRegister(11)}");
            return text.ToString();
        }

        private static string Button(uint value) => value == NavigationRegisters.NoButton ? "none" : value.ToString(CultureInfo.InvariantCulture);

        private static string ButtonName(PlanPage? page, int id) => page?.Buttons.FirstOrDefault(b => b.Id == id)?.Name ?? "?";
    }
}
