using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Performeter.Core.Monitoring;

namespace Performeter.Desktop.Monitoring;

public sealed record Series(string BrushKey, Func<Sample, double?> Select)
{
    public Brush Stroke => (Brush)System.Windows.Application.Current.FindResource(BrushKey);
}
public sealed record Plot(Sample[] Samples, DateTimeOffset Start, TimeSpan Duration,
    Series[] Lines, double Maximum, bool Network = false);

public sealed class PlotView : FrameworkElement
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data), typeof(Plot), typeof(PlotView),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public Plot? Data
    {
        get => (Plot?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public bool Compact { get; set; }

    protected override void OnRender(DrawingContext context)
    {
        if (Data is not { } plot) return;
        var left = Compact ? 0 : plot.Network ? 90 : 43;
        var width = ActualWidth - left - (Compact ? 2 : 6);
        var height = ActualHeight - (Compact ? 6 : 39);
        double top = Compact ? 3 : 10;
        if (height <= 0 || width <= 0) return;

        if (!Compact)
        {
            var grid = new Pen((Brush)FindResource("Line"), 1);
            for (int tick = 0; tick <= 4; tick++)
            {
                var y = top + tick * height / 4;
                var value = plot.Maximum * (4 - tick) / 4;
                var label = plot.Network ? Overview.Rate(value) : $"{value:0}%";
                context.DrawLine(grid, new Point(left, y), new Point(left + width, y));
                Label(label, 0, y - 8);
            }

            var ticks = Math.Clamp((int)(width / 85), 1, 6);
            for (int tick = 0; tick <= ticks; tick++)
            {
                var time = plot.Start + plot.Duration * tick / ticks;
                var format = plot.Duration.TotalMinutes <= 5 ? "HH:mm:ss" : "HH:mm";
                Label(time.LocalDateTime.ToString(format), left + (width - 48) * tick / ticks, top + height + 9);
            }
        }

        foreach (var line in plot.Lines)
        {
            var brush = line.Stroke;
            var geometry = new StreamGeometry();
            Point? end = null;
            DateTimeOffset? previous = null;
            using (var path = geometry.Open())
            {
                foreach (var sample in plot.Samples)
                {
                    if (line.Select(sample) is not double value)
                    {
                        previous = null;
                        continue;
                    }
                    var x = left + width * ((sample.Time - plot.Start) / plot.Duration);
                    var y = top + height * (1 - Math.Clamp(value / plot.Maximum, 0, 1));
                    end = new Point(x, y);
                    if (previous is null || sample.Time - previous > TimeSpan.FromSeconds(18))
                    {
                        path.BeginFigure(end.Value, false, false);
                    }
                    else
                    {
                        path.LineTo(end.Value, true, false);
                    }
                    previous = sample.Time;
                }
            }
            context.DrawGeometry(null, new Pen(brush, 2) { LineJoin = PenLineJoin.Round }, geometry);
            if (end.HasValue) context.DrawEllipse(brush, null, end.Value, 3, 3);
        }

        void Label(string text, double x, double y)
        {
            var label = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface("Consolas"), 12, (Brush)FindResource("Muted"), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            context.DrawText(label, new Point(x, y));
        }
    }
}
