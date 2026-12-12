using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using BluRayMakerPro9000.Authoring.Simulation;
using BluRayMakerPro9000.Windows.Plan;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>The remote-control preview over a synthetic plan, drawn with Skia.</summary>
    public sealed class PlanPreviewTests
    {
        private static Point Center(PlanTestFiles files, int buttonId)
        {
            var button = files.Plan.Menus[0].Pages[0].Buttons.Single(b => b.Id == buttonId);
            return new Point(button.X + (button.Width / 2.0), button.Y + (button.Height / 2.0));
        }

        [AvaloniaFact]
        public void TheMenuIsDrawnFromTheBackgroundAndTheButtonImages()
        {
            using PlanTestFiles files = new();
            PlanTestShell shell = new();
            using PlanPreviewView view = new(shell, files.PlanPath);
            Window window = PlanTestUi.Host(view);

            Assert.Null(view.Error);
            Assert.Equal("main", view.Navigator!.State.MenuId);
            Assert.DoesNotContain(view.Log, l => l.StartsWith("Image problem", StringComparison.Ordinal));
            using WriteableBitmap frame = PlanTestUi.Capture(window);
            (int, int, int) film = PlanTestUi.Pixel(frame, PlanTestUi.PlaneToWindow(view.Screen, window, Center(files, PlanTestFiles.Film)));
            (int, int, int) extra = PlanTestUi.Pixel(frame, PlanTestUi.PlaneToWindow(view.Screen, window, Center(files, PlanTestFiles.Extra)));
            (int, int, int) label = PlanTestUi.Pixel(frame, PlanTestUi.PlaneToWindow(view.Screen, window, Center(files, PlanTestFiles.Label)));
            (int, int, int) background = PlanTestUi.Pixel(frame, PlanTestUi.PlaneToWindow(view.Screen, window, new Point(960, 500)));

            Assert.True(PlanTestUi.Near(film, PlanTestFiles.SelectedColor), $"Film (selected) {film}");
            Assert.True(PlanTestUi.Near(extra, PlanTestFiles.NormalColor), $"Extra (normal) {extra}");
            Assert.True(PlanTestUi.Near(label, PlanTestFiles.LabelColor), $"label {label}");
            Assert.True(PlanTestUi.Near(background, PlanTestFiles.BackgroundColor), $"background {background}");
            window.Close();
        }

        [AvaloniaFact]
        public void ThePlaneKeeps16By9InAnyWindowShape()
        {
            Rect wide = MenuScreen.PlaneArea(new Size(1000, 300));
            Rect tall = MenuScreen.PlaneArea(new Size(400, 900));

            Assert.Equal(16.0 / 9.0, wide.Width / wide.Height, 6);
            Assert.Equal(300, wide.Height, 6);
            Assert.Equal((1000 - wide.Width) / 2, wide.X, 6);
            Assert.Equal(16.0 / 9.0, tall.Width / tall.Height, 6);
            Assert.Equal(400, tall.Width, 6);
        }

        [AvaloniaFact]
        public void RemoteButtonsMoveTheSelectionAndTheLogExplainsNoOps()
        {
            using PlanTestFiles files = new();
            using PlanPreviewView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);
            Button right = PlanTestUi.Find<Button>(view, "RemoteRight");

            right.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            PlanTestUi.Pump();

            Assert.Equal(PlanTestFiles.Extra, view.Navigator!.State.SelectedButtonId);
            Assert.Equal(ButtonDisplayState.Selected, view.Navigator.GetButtonState(PlanTestFiles.Extra));
            Assert.Contains("Press Right", view.Log);

            view.Press(RemoteKey.Up);

            Assert.Equal("Press Up", view.Log[^2]);
            Assert.StartsWith("    nothing happened: Button 2 (Extra) has no Up neighbor", view.Log[^1], StringComparison.Ordinal);

            view.Press(RemoteKey.PopUpMenu);

            Assert.Contains("pop-up", view.Log[^1], StringComparison.OrdinalIgnoreCase);
            window.Close();
        }

        [AvaloniaFact]
        public void ArrowKeysAndEnterOnTheKeyboardWorkLikeTheRemote()
        {
            using PlanTestFiles files = new();
            using PlanPreviewView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);
            view.Focus();

            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            window.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            PlanTestUi.Pump();

            Assert.Equal(PlanTestFiles.Extra, view.Navigator!.State.SelectedButtonId);

            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            PlanTestUi.Pump();

            Assert.Equal(PlayerMode.Title, view.Navigator.State.Mode);
            Assert.Equal(2, view.Navigator.State.Playback!.TitleNumber);

            window.KeyPress(Key.Home, RawInputModifiers.None, PhysicalKey.Home, null);
            PlanTestUi.Pump();

            Assert.Equal(PlayerMode.Menu, view.Navigator.State.Mode);
            window.Close();
        }

        [AvaloniaFact]
        public void ClickingAButtonOnTheMenuSelectsAndActivatesIt()
        {
            using PlanTestFiles files = new();
            using PlanPreviewView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);
            Point extra = PlanTestUi.PlaneToWindow(view.Screen, window, Center(files, PlanTestFiles.Extra));

            window.MouseDown(extra, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(extra, MouseButton.Left, RawInputModifiers.None);
            PlanTestUi.Pump();

            Assert.Contains("Click button 2", view.Log);
            Assert.Contains(view.Log, l => l.Contains("Button 2 (Extra) is activated", StringComparison.Ordinal));
            Assert.Equal(PlayerMode.Title, view.Navigator!.State.Mode);
            Assert.Equal(2, view.Navigator.State.Playback!.TitleNumber);
            window.Close();
        }

        [AvaloniaFact]
        public void LabelsAndEmptySpaceAreNotClickable()
        {
            using PlanTestFiles files = new();
            using PlanPreviewView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);
            int logged = view.Log.Count;

            Assert.Null(view.ClickAt(Center(files, PlanTestFiles.Label)));
            Assert.Null(view.ClickAt(new Point(960, 500)));

            Assert.Equal(logged, view.Log.Count);
            Assert.Equal(PlanTestFiles.Film, view.Navigator!.State.SelectedButtonId);
            window.Close();
        }

        [AvaloniaFact]
        public void OkPlaysATitleAndTheCardShowsTitleChapterAndStreams()
        {
            using PlanTestFiles files = new();
            using PlanPreviewView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);

            view.Press(RemoteKey.Ok);

            Assert.Equal("Playing title 1: The Film, chapter 1, audio 1, subtitles off", view.Screen.Frame.Card);
            Assert.Empty(view.Screen.Frame.Buttons);
            Assert.Null(view.Screen.Frame.Hint);
            TextBlock where = PlanTestUi.Find<TextBlock>(view, "PreviewWhere");
            Assert.StartsWith("Playing title 1: The Film", where.Text, StringComparison.Ordinal);

            view.EndTitle();

            Assert.Equal(PlayerMode.Menu, view.Navigator!.State.Mode);
            Assert.Contains(view.Log, l => l.Contains("reached its end", StringComparison.Ordinal));
            window.Close();
        }

        [AvaloniaFact]
        public void TheInFilmMenuHintIsDrawnWhenItsButtonIsSelected()
        {
            using PlanTestFiles files = new();
            using PlanPreviewView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);
            view.Press(RemoteKey.Ok);
            Assert.Null(view.Screen.Frame.Hint);

            view.Press(RemoteKey.Up);

            Assert.True(view.Navigator!.State.Playback!.InFilmHintVisible);
            Assert.NotNull(view.Screen.Frame.Hint);
            Assert.Equal(new Rect(1600, 50, 200, 60), view.Screen.Frame.Hint!.Value.Area);
            PlanTestUi.Pump();
            using WriteableBitmap frame = PlanTestUi.Capture(window);
            (int, int, int) hint = PlanTestUi.Pixel(frame, PlanTestUi.PlaneToWindow(view.Screen, window, new Point(1700, 80)));
            Assert.True(PlanTestUi.Near(hint, PlanTestFiles.HintColor), $"hint {hint}");

            view.Press(RemoteKey.Ok);

            Assert.Equal(PlayerMode.Menu, view.Navigator.State.Mode);
            window.Close();
        }

        [AvaloniaFact]
        public void TheStillMenuDoesNotLoopAndSaysWhy()
        {
            using PlanTestFiles files = new();
            using PlanPreviewView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);

            view.LoopMenuClip();

            Assert.Contains("still", view.Log[^1], StringComparison.Ordinal);
            window.Close();
        }

        [AvaloniaFact]
        public void AMissingImageIsDrawnAsAPlaceholderAndReportedOnce()
        {
            using PlanTestFiles files = new();
            File.Delete(Path.Combine(files.PlanDirectory, "img", "2n.rgba"));
            using PlanPreviewView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);

            Assert.Single(view.Log, l => l.StartsWith("Image problem: The normal image of button 2 (Extra", StringComparison.Ordinal));
            Assert.Null(view.Screen.Frame.Buttons.Single(b => b.Id == PlanTestFiles.Extra).Image);
            view.Press(RemoteKey.Up);
            Assert.Single(view.Log, l => l.StartsWith("Image problem", StringComparison.Ordinal));
            window.Close();
        }

        [AvaloniaFact]
        public void ABadPlanShowsItsErrorInsteadOfCrashing()
        {
            using PlanTestFiles files = new();
            File.WriteAllText(files.PlanPath, "{ \"format\": \"something-else\", \"schemaVersion\": 1 }");
            PlanTestShell shell = new();
            using PlanPreviewView view = new(shell, files.PlanPath);
            Window window = PlanTestUi.Host(view);

            Assert.Null(view.Navigator);
            Assert.Contains("could not be read", view.Error, StringComparison.Ordinal);
            SelectableTextBlock error = PlanTestUi.Find<SelectableTextBlock>(view, "PreviewError");
            Assert.Equal(view.Error, error.Text);
            view.Press(RemoteKey.Ok);
            Assert.Empty(view.Log);
            window.Close();
        }

        [AvaloniaFact]
        public void APlanThatDoesNotCompileShowsWhy()
        {
            using PlanTestFiles files = new(p => p with { Titles = [], });
            using PlanPreviewView view = new(new PlanTestShell(), files.PlanPath);
            Window window = PlanTestUi.Host(view);

            Assert.Null(view.Navigator);
            Assert.NotNull(view.Error);
            window.Close();
        }
    }
}
