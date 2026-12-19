using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Performeter.Desktop.Monitoring;

// The face is drawn in a fixed coordinate system and scaled by the surrounding Viewbox.
public sealed class Tachometer : FrameworkElement
{
    private const double Center = 120;
    private const double Start = 144;
    private const double Sweep = 252;
    private const int SegmentCount = 50;
    private static readonly Point Pivot = new(Center, Center);
    private static readonly Geometry Pointer = Geometry.Parse("M -17,-3 L 3,-4 104,-1 104,1 3,4 -17,3 Z");
    private readonly RotateTransform needle = new(Start);
    private DrawingGroup? face;

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double?), typeof(Tachometer),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, ValueChanged));

    public double? Value
    {
        get => (double?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private static void ValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var gauge = (Tachometer)sender;
        var previous = gauge.needle.Angle;
        var target = Start + Sweep * Math.Clamp((double?)args.NewValue ?? 0, 0, 100) / 100;
        gauge.needle.BeginAnimation(RotateTransform.AngleProperty, null);
        gauge.needle.Angle = target;
        if (args.NewValue == null || !gauge.IsVisible || !SystemParameters.ClientAreaAnimation) return;

        var motion = new DoubleAnimation(previous, target, TimeSpan.FromMilliseconds(440))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
        gauge.needle.BeginAnimation(RotateTransform.AngleProperty, motion);
    }

    protected override void OnRender(DrawingContext context)
    {
        face ??= DrawFace();
        context.DrawDrawing(face);
        if (Value is not double percent) return;

        var lit = Math.Clamp(percent, 0, 100) * SegmentCount / 100;
        var orange = (Brush)FindResource("Accent");
        var pen = new Pen(orange, 7);
        var hot = new Pen(Brushes.OrangeRed, 7);
        for (var i = 0; i < lit; i++)
        {
            Segment(context, i, i >= 45 ? hot : pen, Math.Min(1, lit - i));
        }

        context.PushTransform(new TranslateTransform(Center, Center));
        context.PushTransform(needle);
        context.DrawGeometry(Brushes.OrangeRed, null, Pointer);
        context.DrawLine(new Pen(Brushes.PeachPuff, 1.6), new Point(12, -1), new Point(103, 0));
        context.Pop();
        context.Pop();

        var cap = new LinearGradientBrush(Color.FromRgb(80, 80, 84), Color.FromRgb(16, 16, 19), 90);
        context.DrawEllipse(cap, new Pen(Brushes.Black, 2), Pivot, 13, 13);
        context.DrawEllipse(Brushes.Black, new Pen(orange, 1.6), Pivot, 7, 7);
        context.DrawEllipse(orange, null, Pivot, 2.5, 2.5);
    }

    private DrawingGroup DrawFace()
    {
        var drawing = new DrawingGroup();
        var bright = (Brush)FindResource("Ink");
        var faint = (Brush)FindResource("Muted");
        var normal = new Pen(new SolidColorBrush(Color.FromRgb(66, 68, 73)), 7);
        var redline = new Pen(new SolidColorBrush(Color.FromRgb(151, 55, 22)), 7);
        var major = new Pen(bright, 2);
        var minor = new Pen(faint, 1);
        var typeface = new Typeface((FontFamily)FindResource("DisplayFont"),
            FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        using (var canvas = drawing.Open())
        {
            var center = new RadialGradientBrush(Color.FromRgb(44, 44, 48), Color.FromRgb(17, 17, 20));
            canvas.DrawEllipse(center, new Pen((Brush)FindResource("Line"), 1), Pivot, 104, 104);
            for (int mark = 0; mark <= SegmentCount; mark++)
            {
                var angle = Start + Sweep * mark / SegmentCount;
                if (mark < SegmentCount) Segment(canvas, mark, mark >= 45 ? redline : normal, 1);

                bool longTick = mark % 5 == 0;
                canvas.DrawLine(longTick ? major : minor, PointAt(angle, longTick ? 89 : 96), PointAt(angle, 102));
                if (mark % 10 != 0) continue;

                var label = new FormattedText((mark * 2).ToString(CultureInfo.InvariantCulture),
                    CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 14, bright,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                var at = PointAt(angle, 75);
                canvas.DrawText(label, new Point(at.X - label.Width / 2, at.Y - label.Height / 2));
            }
        }
        drawing.Freeze();
        return drawing;
    }

    private static void Segment(DrawingContext canvas, int index, Pen pen, double fraction)
    {
        const double gap = 1;
        const double step = Sweep / SegmentCount;
        var startAngle = Start + step * index + gap / 2;
        canvas.DrawLine(pen, PointAt(startAngle, 112), PointAt(startAngle + (step - gap) * fraction, 112));
    }

    private static Point PointAt(double degrees, double radius)
    {
        var radians = degrees * Math.PI / 180;
        return new Point(Center + radius * Math.Cos(radians), Center + radius * Math.Sin(radians));
    }
}
