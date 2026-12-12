using Avalonia;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>
    /// The arithmetic of the menu designer canvas, kept free of controls so it can be tested: fitting the plane into the
    /// canvas, snapping to the grid, moving, resizing and nudging elements inside the plane, hit testing, the safe areas
    /// and where navigation arrows meet a button's edge.
    /// </summary>
    internal static class MenuCanvasGeometry
    {
        /// <summary>Width of the graphics plane in pixels.</summary>
        public const int PlaneWidth = DomainLimits.GraphicsPlaneWidth;

        /// <summary>Height of the graphics plane in pixels.</summary>
        public const int PlaneHeight = DomainLimits.GraphicsPlaneHeight;

        /// <summary>The snapping grid in plane pixels.</summary>
        public const int GridSize = 8;

        /// <summary>The smallest width or height an element can be resized to.</summary>
        public const int MinimumSize = 8;

        /// <summary>The size of the resize handle on screen.</summary>
        public const double HandleSize = 10;

        /// <summary>The title-safe area as a fraction of the plane.</summary>
        public const double TitleSafe = 0.90;

        /// <summary>The action-safe area as a fraction of the plane.</summary>
        public const double ActionSafe = 0.93;

        /// <summary>Fits the plane into the available size, keeping 16:9 and centering it, with a margin on every side.</summary>
        public static CanvasFit Fit(Size available, double margin = 8)
        {
            double width = Math.Max(0, available.Width - (2 * margin));
            double height = Math.Max(0, available.Height - (2 * margin));
            double scale = Math.Min(width / PlaneWidth, height / PlaneHeight);
            if (double.IsNaN(scale) || scale <= 0)
            {
                return new CanvasFit(0, margin, margin);
            }

            return new CanvasFit(scale, (available.Width - (PlaneWidth * scale)) / 2, (available.Height - (PlaneHeight * scale)) / 2);
        }

        /// <summary>Rounds a coordinate to the nearest grid line, or returns it unchanged when snapping is off.</summary>
        public static int Snap(int value, bool snap)
        {
            return snap ? (int)Math.Round(value / (double)GridSize, MidpointRounding.AwayFromZero) * GridSize : value;
        }

        /// <summary>The element's rectangle in plane pixels.</summary>
        public static Rect PlaneRect(MenuElement element)
        {
            ArgumentNullException.ThrowIfNull(element);
            return new Rect(element.X, element.Y, element.Width, element.Height);
        }

        /// <summary>A centered safe area of the plane (for example <see cref="TitleSafe"/>).</summary>
        public static Rect SafeArea(double fraction)
        {
            double width = PlaneWidth * fraction;
            double height = PlaneHeight * fraction;
            return new Rect((PlaneWidth - width) / 2, (PlaneHeight - height) / 2, width, height);
        }

        /// <summary>
        /// Moves an element by a drag delta from where the drag started: the new top-left corner snaps to the grid unless
        /// <paramref name="snap"/> is off, and the element stays inside the plane.
        /// </summary>
        public static MenuElement Move(MenuElement start, double deltaX, double deltaY, bool snap)
        {
            ArgumentNullException.ThrowIfNull(start);
            int x = Snap((int)Math.Round(start.X + deltaX), snap);
            int y = Snap((int)Math.Round(start.Y + deltaY), snap);
            return start with
            {
                X = Math.Clamp(x, 0, Math.Max(0, PlaneWidth - start.Width)),
                Y = Math.Clamp(y, 0, Math.Max(0, PlaneHeight - start.Height)),
            };
        }

        /// <summary>
        /// Resizes an element by dragging its bottom-right corner: the new corner snaps to the grid unless
        /// <paramref name="snap"/> is off; the size stays at least <see cref="MinimumSize"/> and inside the plane.
        /// </summary>
        public static MenuElement Resize(MenuElement start, double deltaX, double deltaY, bool snap)
        {
            ArgumentNullException.ThrowIfNull(start);
            int right = Snap((int)Math.Round(start.X + start.Width + deltaX), snap);
            int bottom = Snap((int)Math.Round(start.Y + start.Height + deltaY), snap);
            return start with
            {
                Width = Math.Clamp(right - start.X, MinimumSize, Math.Max(MinimumSize, PlaneWidth - start.X)),
                Height = Math.Clamp(bottom - start.Y, MinimumSize, Math.Max(MinimumSize, PlaneHeight - start.Y)),
            };
        }

        /// <summary>Moves an element by whole pixels (arrow keys), without snapping, keeping it inside the plane.</summary>
        public static MenuElement Nudge(MenuElement element, int deltaX, int deltaY)
        {
            ArgumentNullException.ThrowIfNull(element);
            return element with
            {
                X = Math.Clamp(element.X + deltaX, 0, Math.Max(0, PlaneWidth - element.Width)),
                Y = Math.Clamp(element.Y + deltaY, 0, Math.Max(0, PlaneHeight - element.Height)),
            };
        }

        /// <summary>The topmost element under a plane point (the list is in drawing order, so the last match wins).</summary>
        public static MenuElement? HitTest(IReadOnlyList<MenuElement> elements, Point plane)
        {
            ArgumentNullException.ThrowIfNull(elements);
            for (int i = elements.Count - 1; i >= 0; i--)
            {
                if (PlaneRect(elements[i]).Contains(plane))
                {
                    return elements[i];
                }
            }

            return null;
        }

        /// <summary>The resize handle of an element on screen: a small square on its bottom-right corner.</summary>
        public static Rect HandleRect(Rect screenRect)
        {
            return new Rect(screenRect.Right - (HandleSize / 2), screenRect.Bottom - (HandleSize / 2), HandleSize, HandleSize);
        }

        /// <summary>Whether a screen point is on the element's resize handle.</summary>
        public static bool IsOnHandle(MenuElement element, Point screen, CanvasFit fit)
        {
            return HandleRect(fit.ToScreen(PlaneRect(element))).Inflate(2).Contains(screen);
        }

        /// <summary>
        /// Where the line from <paramref name="from"/> to the center of <paramref name="target"/> crosses the target's
        /// edge (the tip of a navigation arrow). A point inside the target returns the center.
        /// </summary>
        public static Point EdgePoint(Rect target, Point from)
        {
            Point center = target.Center;
            double dx = from.X - center.X;
            double dy = from.Y - center.Y;
            if (target.Contains(from) || (dx == 0 && dy == 0))
            {
                return center;
            }

            double halfWidth = target.Width / 2;
            double halfHeight = target.Height / 2;
            double scaleX = dx == 0 ? double.PositiveInfinity : halfWidth / Math.Abs(dx);
            double scaleY = dy == 0 ? double.PositiveInfinity : halfHeight / Math.Abs(dy);
            double t = Math.Min(scaleX, scaleY);
            return new Point(center.X + (dx * t), center.Y + (dy * t));
        }
    }
}
