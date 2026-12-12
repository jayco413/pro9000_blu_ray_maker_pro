using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>
    /// The TV screen of the preview: draws a <see cref="ScreenFrame"/> on a 1920x1080 plane scaled to fit (16:9 kept,
    /// black bars around it) and reports clicks in plane coordinates.
    /// </summary>
    internal sealed class MenuScreen : Control, ICustomHitTest
    {
        /// <summary>The plane width.</summary>
        public const double PlaneWidth = 1920;

        /// <summary>The plane height.</summary>
        public const double PlaneHeight = 1080;

        private static readonly IBrush CardBrush = new SolidColorBrush(Color.Parse("#FF101418"));
        private static readonly IBrush MissingFill = new SolidColorBrush(Color.Parse("#40B3261E"));
        private static readonly IPen MissingPen = new Pen(new SolidColorBrush(Color.Parse("#FFE04040")), 3);
        private ScreenFrame _frame = ScreenFrame.Empty;

        /// <summary>Initializes a new instance of the <see cref="MenuScreen"/> class.</summary>
        public MenuScreen()
        {
            Name = "PreviewScreen";
            AutomationProperties.SetName(this, "Menu preview");
            ClipToBounds = true;
            Cursor = new Cursor(StandardCursorType.Hand);
        }

        /// <summary>Raised when the plane is clicked, with the point in plane coordinates.</summary>
        public event EventHandler<Point>? PlaneClicked;

        /// <summary>Gets the frame shown.</summary>
        public ScreenFrame Frame => _frame;

        /// <summary>Shows a frame.</summary>
        public void Show(ScreenFrame frame)
        {
            _frame = frame;
            InvalidateVisual();
        }

        /// <summary>Returns where the plane is drawn inside a control of the given size (uniform fit, centered).</summary>
        public static Rect PlaneArea(Size size)
        {
            if (size.Width <= 0 || size.Height <= 0)
            {
                return default;
            }

            double scale = Math.Min(size.Width / PlaneWidth, size.Height / PlaneHeight);
            double width = PlaneWidth * scale;
            double height = PlaneHeight * scale;
            return new Rect((size.Width - width) / 2, (size.Height - height) / 2, width, height);
        }

        /// <summary>Converts a point of the control to the plane, or null when it is on the black bars.</summary>
        public Point? ToPlane(Point point)
        {
            Rect area = PlaneArea(Bounds.Size);
            if (area.Width <= 0 || !area.Contains(point))
            {
                return null;
            }

            double scale = area.Width / PlaneWidth;
            return new Point((point.X - area.X) / scale, (point.Y - area.Y) / scale);
        }

        /// <inheritdoc />
        public bool HitTest(Point point) => new Rect(Bounds.Size).Contains(point);

        /// <inheritdoc />
        public override void Render(DrawingContext context)
        {
            context.FillRectangle(Brushes.Black, new Rect(Bounds.Size));
            Rect area = PlaneArea(Bounds.Size);
            if (area.Width <= 0)
            {
                return;
            }

            double scale = area.Width / PlaneWidth;
            Rect plane = new(0, 0, PlaneWidth, PlaneHeight);
            using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(area.X, area.Y)))
            using (context.PushClip(plane))
            {
                if (_frame.Card is string card)
                {
                    context.FillRectangle(CardBrush, plane);
                    FormattedText text = new(card, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 40, Brushes.White)
                    {
                        MaxTextWidth = PlaneWidth - 240,
                        TextAlignment = TextAlignment.Center,
                    };
                    context.DrawText(text, new Point(120, (PlaneHeight - text.Height) / 2));
                }
                else if (_frame.Background is IImage background)
                {
                    context.DrawImage(background, new Rect(background.Size), plane);
                }
                else
                {
                    context.FillRectangle(CardBrush, plane);
                }

                foreach (ScreenButton button in _frame.Buttons)
                {
                    if (button.Image is IImage image)
                    {
                        context.DrawImage(image, new Rect(image.Size), button.Area);
                    }
                    else
                    {
                        context.DrawRectangle(MissingFill, MissingPen, button.Area);
                        FormattedText label = new(button.Name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 22, Brushes.White)
                        {
                            MaxTextWidth = Math.Max(1, button.Area.Width - 8),
                            MaxLineCount = 2,
                        };
                        context.DrawText(label, button.Area.TopLeft + new Point(4, 4));
                    }
                }

                if (_frame.Hint is { } hint)
                {
                    context.DrawImage(hint.Image, new Rect(hint.Image.Size), hint.Area);
                }
            }
        }

        /// <inheritdoc />
        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            if (ToPlane(e.GetPosition(this)) is Point point)
            {
                PlaneClicked?.Invoke(this, point);
                e.Handled = true;
            }
        }
    }
}
