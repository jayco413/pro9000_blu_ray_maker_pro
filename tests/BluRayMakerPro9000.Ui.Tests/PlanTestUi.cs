using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using BluRayMakerPro9000.Windows.Plan;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>Hosts a view in a headless window and reads back what Skia drew.</summary>
    internal static class PlanTestUi
    {
        public static Window Host(Control content, double width = 1200, double height = 700)
        {
            Window window = new() { Width = width, Height = height, Content = content };
            window.Show();
            Pump();
            return window;
        }

        /// <summary>Finds a named control in a view (code-built views have no name scope).</summary>
        public static T Find<T>(Control root, string name)
            where T : Control
        {
            return root.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name)
                ?? throw new InvalidOperationException($"No {typeof(T).Name} named {name}.");
        }

        /// <summary>Lists the controls of a type in a view.</summary>
        public static IReadOnlyList<T> All<T>(Control root) => root.GetLogicalDescendants().OfType<T>().ToList();

        public static void Pump() => Dispatcher.UIThread.RunJobs();

        /// <summary>Waits (pumping the UI thread) until a condition holds or the time runs out.</summary>
        public static async Task<bool> WaitAsync(Func<bool> condition, int milliseconds = 20_000)
        {
            DateTime end = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (!condition())
            {
                if (DateTime.UtcNow > end)
                {
                    return false;
                }

                Pump();
                await Task.Delay(20);
            }

            Pump();
            return true;
        }

        public static WriteableBitmap Capture(Window window)
        {
            Bitmap frame = window.CaptureRenderedFrame() ?? throw new InvalidOperationException("No frame rendered.");
            WriteableBitmap copy = new(frame.PixelSize, frame.Dpi, frame.Format ?? PixelFormat.Bgra8888, AlphaFormat.Premul);
            using (ILockedFramebuffer buffer = copy.Lock())
            {
                frame.CopyPixels(new PixelRect(frame.PixelSize), buffer.Address, buffer.RowBytes * buffer.Size.Height, buffer.RowBytes);
            }

            frame.Dispose();
            return copy;
        }

        public static unsafe (int R, int G, int B) Pixel(WriteableBitmap bitmap, Point point)
        {
            using ILockedFramebuffer buffer = bitmap.Lock();
            byte* row = (byte*)buffer.Address + ((int)point.Y * buffer.RowBytes);
            byte* p = row + ((int)point.X * 4);
            return buffer.Format == PixelFormat.Rgba8888 ? (p[0], p[1], p[2]) : (p[2], p[1], p[0]);
        }

        /// <summary>Converts a point of the 1920x1080 plane to window coordinates.</summary>
        public static Point PlaneToWindow(MenuScreen screen, Window window, Point plane)
        {
            Rect area = MenuScreen.PlaneArea(screen.Bounds.Size);
            double scale = area.Width / MenuScreen.PlaneWidth;
            Point inScreen = new(area.X + (plane.X * scale), area.Y + (plane.Y * scale));
            return screen.TranslatePoint(inScreen, window) ?? throw new InvalidOperationException("The screen is not in the window.");
        }

        public static bool Near((int R, int G, int B) actual, (byte R, byte G, byte B) expected, int tolerance = 12)
        {
            return Math.Abs(actual.R - expected.R) <= tolerance && Math.Abs(actual.G - expected.G) <= tolerance && Math.Abs(actual.B - expected.B) <= tolerance;
        }
    }
}
