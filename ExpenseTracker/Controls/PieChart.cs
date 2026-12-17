using System.Globalization;
using System.Windows;
using System.Windows.Media;
using ExpenseTracker.Models;

namespace ExpenseTracker.Controls;

/// <summary>
/// A lightweight pie/donut chart drawn with WPF geometry (no external chart library).
/// Bind <see cref="Slices"/> to a list of CategoryTotal.
/// </summary>
public class PieChart : FrameworkElement
{
    public static readonly DependencyProperty SlicesProperty =
        DependencyProperty.Register(nameof(Slices), typeof(IEnumerable<CategoryTotal>), typeof(PieChart),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public IEnumerable<CategoryTotal>? Slices
    {
        get => (IEnumerable<CategoryTotal>?)GetValue(SlicesProperty);
        set => SetValue(SlicesProperty, value);
    }

    public static readonly DependencyProperty CenterTextProperty =
        DependencyProperty.Register(nameof(CenterText), typeof(string), typeof(PieChart),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public string CenterText
    {
        get => (string)GetValue(CenterTextProperty);
        set => SetValue(CenterTextProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 10) return;

        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        double radius = size / 2 - 4;
        var slices = Slices?.Where(s => s.Total > 0).ToList() ?? new List<CategoryTotal>();
        double total = slices.Sum(s => (double)s.Total);

        if (total <= 0)
        {
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0)), null, center, radius, radius);
        }
        else
        {
            var pen = new Pen(Brushes.White, 2);
            double startAngle = -90;

            foreach (var slice in slices)
            {
                double sweep = (double)slice.Total / total * 360.0;
                var brush = ToBrush(slice.ColorHex);

                if (sweep >= 359.99)
                {
                    dc.DrawEllipse(brush, pen, center, radius, radius);
                }
                else
                {
                    var geometry = new StreamGeometry();
                    using (var ctx = geometry.Open())
                    {
                        ctx.BeginFigure(center, isFilled: true, isClosed: true);
                        ctx.LineTo(PointOnCircle(center, radius, startAngle), isStroked: true, isSmoothJoin: true);
                        ctx.ArcTo(PointOnCircle(center, radius, startAngle + sweep), new Size(radius, radius), 0,
                                  isLargeArc: sweep > 180, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: true);
                    }
                    geometry.Freeze();
                    dc.DrawGeometry(brush, pen, geometry);
                }
                startAngle += sweep;
            }
        }

        // Donut hole with the centre text.
        double hole = radius * 0.55;
        dc.DrawEllipse(Brushes.White, null, center, hole, hole);

        if (!string.IsNullOrEmpty(CenterText) || total <= 0)
        {
            var text = new FormattedText(total <= 0 ? "No data" : CenterText,
                CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal),
                13, new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55)), VisualTreeHelper.GetDpi(this).PixelsPerDip)
            {
                TextAlignment = TextAlignment.Center,
                MaxTextWidth = hole * 2 - 8
            };
            dc.DrawText(text, new Point(center.X - text.MaxTextWidth / 2, center.Y - text.Height / 2));
        }
    }

    private static Point PointOnCircle(Point center, double radius, double angleDegrees)
    {
        double rad = angleDegrees * Math.PI / 180.0;
        return new Point(center.X + radius * Math.Cos(rad), center.Y + radius * Math.Sin(rad));
    }

    private static Brush ToBrush(string hex)
    {
        try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }
        catch (FormatException) { return Brushes.Gray; }
    }
}
