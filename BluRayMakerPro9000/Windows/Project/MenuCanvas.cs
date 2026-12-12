using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;
using BluRayMakerPro9000.Domain.Enums;
using BluRayMakerPro9000.Domain.Models;

namespace BluRayMakerPro9000.Windows.ProjectWindows
{
    /// <summary>
    /// The WYSIWYG page of the menu designer: the 1920x1080 plane scaled to fit (16:9 kept), the page background or a dark
    /// grey frame, the title-safe (90%) and action-safe (93%) guides, the elements as labeled rectangles and, when asked,
    /// the navigation links as arrows. Click selects; dragging moves; dragging the corner handle resizes; both snap to an
    /// 8-pixel grid unless Shift is held; arrow keys nudge (8 px, Shift 1 px). Edits change <see cref="Elements"/> in place
    /// and raise <see cref="ElementChanged"/>.
    /// </summary>
    internal sealed class MenuCanvas : Control, ICustomHitTest
    {
        private static readonly IBrush Backdrop = new SolidColorBrush(Color.Parse("#FF1B1D22"));
        private static readonly IBrush EmptyFrame = new SolidColorBrush(Color.Parse("#FF3A3D44"));
        private static readonly Pen FramePen = new(new SolidColorBrush(Color.Parse("#FF6B7080")), 1);
        private static readonly Pen TitleSafePen = new(new SolidColorBrush(Color.Parse("#B000D0FF")), 1, new DashStyle([6, 4], 0));
        private static readonly Pen ActionSafePen = new(new SolidColorBrush(Color.Parse("#B0FFC400")), 1, new DashStyle([2, 3], 0));
        private static readonly IBrush ButtonFill = new SolidColorBrush(Color.Parse("#553D7BFF"));
        private static readonly IBrush TextFill = new SolidColorBrush(Color.Parse("#4435C46A"));
        private static readonly IBrush ImageFill = new SolidColorBrush(Color.Parse("#44B05CFF"));
        private static readonly Pen ElementPen = new(new SolidColorBrush(Color.Parse("#FFDCE6FF")), 1);
        private static readonly Pen SelectedPen = new(new SolidColorBrush(Color.Parse("#FFFF8A1F")), 2.5);
        private static readonly IBrush HandleFill = new SolidColorBrush(Color.Parse("#FFFF8A1F"));
        private static readonly IBrush LabelBrush = Brushes.White;
        private static readonly IBrush GuideLabelBrush = new SolidColorBrush(Color.Parse("#B0FFFFFF"));
        private static readonly Pen ArrowPen = new(new SolidColorBrush(Color.Parse("#FF7CFFB2")), 1.5);

        private Mode _mode;
        private Point _dragStart;
        private MenuElement? _startElement;

        /// <summary>Initializes a new instance of the <see cref="MenuCanvas"/> class.</summary>
        public MenuCanvas()
        {
            Focusable = true;
            ClipToBounds = true;
            Name = "MenuCanvas";
            Avalonia.Automation.AutomationProperties.SetName(this, "Menu page canvas");
        }

        /// <summary>Raised when the selection changes (null: nothing selected).</summary>
        public event EventHandler<Guid?>? SelectionChanged;

        /// <summary>Raised whenever a drag, resize or nudge changes an element.</summary>
        public event EventHandler<MenuElement>? ElementChanged;

        private enum Mode
        {
            None,
            Move,
            Resize,
        }

        /// <summary>Gets or sets the elements of the page, in drawing order. The canvas replaces entries when editing.</summary>
        public List<MenuElement> Elements { get; set; } = [];

        /// <summary>Gets or sets the selected element id.</summary>
        public Guid? SelectedId { get; set; }

        /// <summary>Gets or sets the button selected when the page opens.</summary>
        public Guid? DefaultId { get; set; }

        /// <summary>Gets or sets the background image, or null for the grey frame.</summary>
        public IImage? BackgroundImage { get; set; }

        /// <summary>Gets or sets whether the navigation links are drawn as arrows.</summary>
        public bool ShowNavigation { get; set; }

        /// <summary>Gets where the plane is drawn in the current size.</summary>
        public CanvasFit Fit => MenuCanvasGeometry.Fit(Bounds.Size);

        /// <summary>Gets the selected element.</summary>
        public MenuElement? Selected => Elements.FirstOrDefault(e => e.MenuElementId == SelectedId);

        /// <inheritdoc />
        public bool HitTest(Point point) => true;

        /// <summary>Selects an element (or nothing) and raises <see cref="SelectionChanged"/>.</summary>
        public void Select(Guid? id)
        {
            SelectedId = id;
            InvalidateVisual();
            SelectionChanged?.Invoke(this, id);
        }

        /// <inheritdoc />
        public override void Render(DrawingContext context)
        {
            Rect bounds = new(Bounds.Size);
            context.FillRectangle(Backdrop, bounds);
            CanvasFit fit = Fit;
            if (fit.Scale <= 0)
            {
                return;
            }

            Rect frame = fit.Frame;
            if (BackgroundImage is { } image)
            {
                context.FillRectangle(Brushes.Black, frame);
                context.DrawImage(image, new Rect(image.Size), frame);
            }
            else
            {
                context.FillRectangle(EmptyFrame, frame);
            }

            context.DrawRectangle(FramePen, frame);
            Rect actionSafe = fit.ToScreen(MenuCanvasGeometry.SafeArea(MenuCanvasGeometry.ActionSafe));
            Rect titleSafe = fit.ToScreen(MenuCanvasGeometry.SafeArea(MenuCanvasGeometry.TitleSafe));
            context.DrawRectangle(ActionSafePen, actionSafe);
            context.DrawRectangle(TitleSafePen, titleSafe);
            DrawText(context, "action safe 93%", actionSafe.BottomLeft + new Point(4, -13), 9, GuideLabelBrush);
            DrawText(context, "title safe 90%", titleSafe.TopLeft + new Point(4, 1), 9, GuideLabelBrush);

            foreach (MenuElement element in Elements)
            {
                DrawElement(context, fit, element);
            }

            if (ShowNavigation)
            {
                foreach (MenuElement element in Elements)
                {
                    DrawNavigation(context, fit, element);
                }
            }

            if (Selected is { } selected)
            {
                Rect rect = fit.ToScreen(MenuCanvasGeometry.PlaneRect(selected));
                context.DrawRectangle(SelectedPen, rect);
                context.FillRectangle(HandleFill, MenuCanvasGeometry.HandleRect(rect));
            }
        }

        /// <inheritdoc />
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            Focus();
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            Point point = e.GetPosition(this);
            CanvasFit fit = Fit;
            if (Selected is { } selected && MenuCanvasGeometry.IsOnHandle(selected, point, fit))
            {
                Begin(Mode.Resize, selected, point, e);
                return;
            }

            MenuElement? hit = MenuCanvasGeometry.HitTest(Elements, fit.ToPlane(point));
            if (hit?.MenuElementId != SelectedId)
            {
                Select(hit?.MenuElementId);
            }

            if (hit is not null)
            {
                Begin(Mode.Move, hit, point, e);
            }
        }

        /// <inheritdoc />
        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (_mode == Mode.None || _startElement is null)
            {
                return;
            }

            CanvasFit fit = Fit;
            if (fit.Scale <= 0)
            {
                return;
            }

            Point point = e.GetPosition(this);
            double dx = (point.X - _dragStart.X) / fit.Scale;
            double dy = (point.Y - _dragStart.Y) / fit.Scale;
            bool snap = !e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            MenuElement changed = _mode == Mode.Move
                ? MenuCanvasGeometry.Move(_startElement, dx, dy, snap)
                : MenuCanvasGeometry.Resize(_startElement, dx, dy, snap);
            Replace(changed);
        }

        /// <inheritdoc />
        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (_mode != Mode.None)
            {
                _mode = Mode.None;
                _startElement = null;
                e.Pointer.Capture(null);
            }
        }

        /// <inheritdoc />
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Selected is not { } selected)
            {
                return;
            }

            int step = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 1 : MenuCanvasGeometry.GridSize;
            (int dx, int dy) = e.Key switch
            {
                Key.Left => (-step, 0),
                Key.Right => (step, 0),
                Key.Up => (0, -step),
                Key.Down => (0, step),
                _ => (0, 0),
            };
            if (dx != 0 || dy != 0)
            {
                Replace(MenuCanvasGeometry.Nudge(selected, dx, dy));
                e.Handled = true;
            }
        }

        private static void DrawText(DrawingContext context, string text, Point origin, double size, IBrush brush, double maxWidth = double.PositiveInfinity)
        {
            FormattedText formatted = new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, size, brush)
            {
                MaxTextWidth = Math.Max(1, maxWidth),
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
            };
            context.DrawText(formatted, origin);
        }

        private static IBrush FillOf(MenuElement element) => element.ElementKind switch
        {
            MenuElementKind.Button => ButtonFill,
            MenuElementKind.Text => TextFill,
            _ => ImageFill,
        };

        private void DrawElement(DrawingContext context, CanvasFit fit, MenuElement element)
        {
            Rect rect = fit.ToScreen(MenuCanvasGeometry.PlaneRect(element));
            context.FillRectangle(FillOf(element), rect);
            context.DrawRectangle(ElementPen, rect);
            double size = Math.Clamp(28 * fit.Scale, 9, 16);
            string name = element.MenuElementId == DefaultId ? $"{element.ElementName} (default)" : element.ElementName;
            using (context.PushClip(rect))
            {
                DrawText(context, name, rect.TopLeft + new Point(4, 2), size, LabelBrush, rect.Width - 8);
                if (!string.IsNullOrEmpty(element.LabelText) && rect.Height > (size * 2.6))
                {
                    DrawText(context, $"\"{element.LabelText}\"", rect.TopLeft + new Point(4, 4 + (size * 1.3)), size * 0.85, GuideLabelBrush, rect.Width - 8);
                }
            }
        }

        private void DrawNavigation(DrawingContext context, CanvasFit fit, MenuElement element)
        {
            Rect from = fit.ToScreen(MenuCanvasGeometry.PlaneRect(element));
            foreach ((Guid? target, double offsetX, double offsetY) in new (Guid?, double, double)[]
            {
                (element.UpElementId, -4, 0), (element.DownElementId, 4, 0), (element.LeftElementId, 0, -4), (element.RightElementId, 0, 4),
            })
            {
                if (target is not Guid id || Elements.FirstOrDefault(e => e.MenuElementId == id) is not { } neighbor || id == element.MenuElementId)
                {
                    continue;
                }

                Rect to = fit.ToScreen(MenuCanvasGeometry.PlaneRect(neighbor));
                Point start = MenuCanvasGeometry.EdgePoint(from, to.Center) + new Point(offsetX, offsetY);
                Point tip = MenuCanvasGeometry.EdgePoint(to, from.Center) + new Point(offsetX, offsetY);
                context.DrawLine(ArrowPen, start, tip);
                Vector direction = tip - start;
                double length = Math.Sqrt((direction.X * direction.X) + (direction.Y * direction.Y));
                if (length < 1)
                {
                    continue;
                }

                Vector unit = direction / length;
                Vector normal = new(-unit.Y, unit.X);
                context.DrawLine(ArrowPen, tip, tip - (unit * 9) + (normal * 5));
                context.DrawLine(ArrowPen, tip, tip - (unit * 9) - (normal * 5));
            }
        }

        private void Begin(Mode mode, MenuElement element, Point point, PointerPressedEventArgs e)
        {
            _mode = mode;
            _startElement = element;
            _dragStart = point;
            e.Pointer.Capture(this);
            e.Handled = true;
        }

        private void Replace(MenuElement changed)
        {
            int index = Elements.FindIndex(x => x.MenuElementId == changed.MenuElementId);
            if (index < 0 || Elements[index] == changed)
            {
                return;
            }

            Elements[index] = changed;
            InvalidateVisual();
            ElementChanged?.Invoke(this, changed);
        }
    }
}
