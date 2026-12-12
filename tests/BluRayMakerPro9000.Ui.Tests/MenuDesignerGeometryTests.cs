using Avalonia;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;
using BluRayMakerPro9000.Windows.ProjectWindows;

namespace BluRayMakerPro9000.Ui.Tests
{
    /// <summary>The pure arithmetic of the menu designer canvas.</summary>
    public sealed class MenuDesignerGeometryTests
    {
        private static MenuElement Element(int x, int y, int width = 200, int height = 80, string name = "A") => new()
        {
            MenuElementId = Guid.NewGuid(),
            MenuPageId = Guid.Empty,
            ElementKind = MenuElementKind.Button,
            ElementName = name,
            X = x,
            Y = y,
            Width = width,
            Height = height,
        };

        [Fact]
        public void TheFitKeeps16By9AndCentersThePlane()
        {
            CanvasFit wide = MenuCanvasGeometry.Fit(new Size(1000, 400), margin: 0);
            Assert.Equal(400.0 / 1080, wide.Scale, 9);
            Assert.Equal((1000 - (1920 * wide.Scale)) / 2, wide.OffsetX, 9);
            Assert.Equal(0, wide.OffsetY, 9);
            Assert.Equal(16.0 / 9, wide.Frame.Width / wide.Frame.Height, 9);

            CanvasFit tall = MenuCanvasGeometry.Fit(new Size(976, 1000), margin: 8);
            Assert.Equal(960.0 / 1920, tall.Scale, 9);
            Assert.Equal(8, tall.OffsetX, 9);
            Assert.Equal((1000 - 540) / 2.0, tall.OffsetY, 9);
        }

        [Fact]
        public void ScreenAndPlanePointsRoundTrip()
        {
            CanvasFit fit = MenuCanvasGeometry.Fit(new Size(980, 560));
            Point plane = new(333, 777);
            Point back = fit.ToPlane(fit.ToScreen(plane));
            Assert.Equal(plane.X, back.X, 6);
            Assert.Equal(plane.Y, back.Y, 6);
            Assert.Equal(default, MenuCanvasGeometry.Fit(new Size(0, 0)).ToPlane(new Point(5, 5)));
        }

        [Theory]
        [InlineData(0, true, 0)]
        [InlineData(3, true, 0)]
        [InlineData(4, true, 8)]
        [InlineData(13, true, 16)]
        [InlineData(13, false, 13)]
        [InlineData(-5, true, -8)]
        public void SnappingRoundsToTheEightPixelGrid(int value, bool snap, int expected)
        {
            Assert.Equal(expected, MenuCanvasGeometry.Snap(value, snap));
        }

        [Fact]
        public void MovingSnapsTheCornerAndStaysInsideThePlane()
        {
            MenuElement start = Element(100, 100);
            MenuElement moved = MenuCanvasGeometry.Move(start, 37.4, 21.6, snap: true);
            Assert.Equal((136, 120), (moved.X, moved.Y));

            MenuElement free = MenuCanvasGeometry.Move(start, 37.4, 21.6, snap: false);
            Assert.Equal((137, 122), (free.X, free.Y));

            MenuElement clamped = MenuCanvasGeometry.Move(start, 5000, -500, snap: true);
            Assert.Equal((1920 - 200, 0), (clamped.X, clamped.Y));
            Assert.Equal((200, 80), (clamped.Width, clamped.Height));
        }

        [Fact]
        public void ResizingSnapsTheBottomRightCornerWithAMinimumAndTheEdgeOfThePlane()
        {
            MenuElement start = Element(100, 100, 200, 80);
            MenuElement grown = MenuCanvasGeometry.Resize(start, 29, 13, snap: true);
            Assert.Equal((228, 92), (grown.Width, grown.Height));
            Assert.Equal((100, 100), (grown.X, grown.Y));

            MenuElement free = MenuCanvasGeometry.Resize(start, 29, 13, snap: false);
            Assert.Equal((229, 93), (free.Width, free.Height));

            MenuElement tiny = MenuCanvasGeometry.Resize(start, -1000, -1000, snap: true);
            Assert.Equal((MenuCanvasGeometry.MinimumSize, MenuCanvasGeometry.MinimumSize), (tiny.Width, tiny.Height));

            MenuElement huge = MenuCanvasGeometry.Resize(start, 5000, 5000, snap: true);
            Assert.Equal((1920 - 100, 1080 - 100), (huge.Width, huge.Height));
        }

        [Fact]
        public void NudgingMovesByWholePixelsInsideThePlane()
        {
            Assert.Equal((108, 99), (MenuCanvasGeometry.Nudge(Element(100, 100), 8, -1).X, MenuCanvasGeometry.Nudge(Element(100, 100), 8, -1).Y));
            MenuElement atEdge = MenuCanvasGeometry.Nudge(Element(0, 1000), -8, 8);
            Assert.Equal((0, 1000), (atEdge.X, atEdge.Y));
        }

        [Fact]
        public void HitTestingFindsTheTopmostElement()
        {
            MenuElement below = Element(100, 100, 300, 200, "below");
            MenuElement above = Element(200, 150, 100, 100, "above");
            List<MenuElement> elements = [below, above];

            Assert.Same(above, MenuCanvasGeometry.HitTest(elements, new Point(250, 200)));
            Assert.Same(below, MenuCanvasGeometry.HitTest(elements, new Point(120, 120)));
            Assert.Null(MenuCanvasGeometry.HitTest(elements, new Point(50, 50)));
        }

        [Fact]
        public void TheHandleSitsOnTheBottomRightCornerOnScreen()
        {
            CanvasFit fit = new(0.5, 10, 20);
            MenuElement element = Element(100, 100, 200, 80);
            Point corner = fit.ToScreen(new Point(300, 180));
            Assert.Equal(new Point(160, 110), corner);
            Assert.True(MenuCanvasGeometry.IsOnHandle(element, corner, fit));
            Assert.True(MenuCanvasGeometry.IsOnHandle(element, corner + new Point(-5, 5), fit));
            Assert.False(MenuCanvasGeometry.IsOnHandle(element, fit.ToScreen(new Point(200, 140)), fit));
        }

        [Fact]
        public void SafeAreasAreCenteredFractionsOfThePlane()
        {
            Rect title = MenuCanvasGeometry.SafeArea(MenuCanvasGeometry.TitleSafe);
            Assert.Equal(new Rect(96, 54, 1728, 972), title);
            Rect action = MenuCanvasGeometry.SafeArea(MenuCanvasGeometry.ActionSafe);
            Assert.Equal(67.2, action.X, 6);
            Assert.Equal(37.8, action.Y, 6);
            Assert.Equal(1785.6, action.Width, 6);
        }

        [Fact]
        public void ArrowTipsMeetTheTargetEdge()
        {
            Rect target = new(100, 100, 100, 50);
            Assert.Equal(new Point(100, 125), MenuCanvasGeometry.EdgePoint(target, new Point(0, 125)));
            Assert.Equal(new Point(150, 150), MenuCanvasGeometry.EdgePoint(target, new Point(150, 400)));
            Point corner = MenuCanvasGeometry.EdgePoint(target, new Point(400, 325));
            Assert.Equal(181.25, corner.X, 6);
            Assert.Equal(150, corner.Y, 6);
            Assert.Equal(target.Center, MenuCanvasGeometry.EdgePoint(target, new Point(120, 120)));
        }
    }
}
