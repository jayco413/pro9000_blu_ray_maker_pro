using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace BluRayMakerPro9000.Windows.Plan
{
    /// <summary>
    /// A bar of the disc capacity: the used bytes filled (green within the usable budget, amber in the safety margin,
    /// red past the capacity) and a line where the usable budget ends.
    /// </summary>
    internal sealed class CapacityBar : Control
    {
        private static readonly IBrush Track = new SolidColorBrush(Color.Parse("#FFE1E5EC"));
        private static readonly IBrush MarginZone = new SolidColorBrush(Color.Parse("#FFF3D9B1"));
        private static readonly IPen Border = new Pen(new SolidColorBrush(Color.Parse("#FF8A9BB8")), 1);
        private static readonly IPen UsableLine = new Pen(Brushes.Black, 2);

        /// <summary>Initializes a new instance of the <see cref="CapacityBar"/> class.</summary>
        public CapacityBar()
        {
            Name = "BudgetBar";
            Height = 26;
        }

        /// <summary>Gets the bytes used.</summary>
        public long Used { get; private set; }

        /// <summary>Gets the usable bytes (capacity minus the safety margin).</summary>
        public long Usable { get; private set; }

        /// <summary>Gets the capacity.</summary>
        public long Capacity { get; private set; }

        /// <summary>Gets the fill color for the current values.</summary>
        public IBrush Fill => Used > Capacity ? ViewParts.FailedBrush : Used > Usable ? ViewParts.WarningBrush : ViewParts.OkBrush;

        /// <summary>Shows new values.</summary>
        public void Show(long used, long usable, long capacity)
        {
            Used = used;
            Usable = usable;
            Capacity = capacity;
            InvalidateVisual();
        }

        /// <inheritdoc />
        public override void Render(DrawingContext context)
        {
            Rect bar = new(Bounds.Size);
            context.FillRectangle(Track, bar);
            long scale = Math.Max(Capacity, Used);
            if (scale > 0)
            {
                double usableX = bar.Width * Usable / scale;
                double capacityX = bar.Width * Capacity / scale;
                context.FillRectangle(MarginZone, new Rect(usableX, 0, Math.Max(0, capacityX - usableX), bar.Height));
                context.FillRectangle(Fill, new Rect(0, 4, bar.Width * Used / scale, bar.Height - 8));
                context.DrawLine(UsableLine, new Point(usableX, 0), new Point(usableX, bar.Height));
            }

            context.DrawRectangle(null, Border, bar);
        }
    }
}
