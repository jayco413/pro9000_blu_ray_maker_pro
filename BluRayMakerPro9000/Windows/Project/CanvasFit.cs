using Avalonia;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>
    /// Where the 1920x1080 graphics plane sits inside the designer canvas: a uniform scale (keeping 16:9) and the
    /// offset of the plane's top-left corner, so plane pixels and screen points convert both ways.
    /// </summary>
    /// <param name="Scale">Screen units per plane pixel.</param>
    /// <param name="OffsetX">Left edge of the plane on screen.</param>
    /// <param name="OffsetY">Top edge of the plane on screen.</param>
    internal readonly record struct CanvasFit(double Scale, double OffsetX, double OffsetY)
    {
        /// <summary>Gets the plane's rectangle on screen.</summary>
        public Rect Frame => new(OffsetX, OffsetY, MenuCanvasGeometry.PlaneWidth * Scale, MenuCanvasGeometry.PlaneHeight * Scale);

        /// <summary>Converts a plane point to a screen point.</summary>
        public Point ToScreen(Point plane) => new(OffsetX + (plane.X * Scale), OffsetY + (plane.Y * Scale));

        /// <summary>Converts a plane rectangle to a screen rectangle.</summary>
        public Rect ToScreen(Rect plane) => new(ToScreen(plane.TopLeft), new Size(plane.Width * Scale, plane.Height * Scale));

        /// <summary>Converts a screen point to a plane point (not clamped).</summary>
        public Point ToPlane(Point screen) => Scale <= 0 ? default : new((screen.X - OffsetX) / Scale, (screen.Y - OffsetY) / Scale);
    }
}
