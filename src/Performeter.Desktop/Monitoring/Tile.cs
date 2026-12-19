using CommunityToolkit.Mvvm.ComponentModel;
using Performeter.Core.Monitoring;

namespace Performeter.Desktop.Monitoring;

public sealed partial class Tile(string label, string icon, Series series, Func<Sample, string> describe)
    : ObservableObject
{
    public string Label { get; } = label;
    public string Icon { get; } = icon;
    public Series Series { get; } = series;

    [ObservableProperty] private double? percent;
    [ObservableProperty] private string detail = "Collecting samples…";
    [ObservableProperty] private Plot? plot;
    [ObservableProperty] private string average = "—";
    [ObservableProperty] private string peak = "—";

    public void Update(Sample sample, Plot history)
    {
        Percent = Series.Select(sample);
        Detail = Percent.HasValue ? describe(sample) : "Counter unavailable";
        Plot = history with { Lines = [Series] };

        int count = 0;
        double sum = 0;
        double max = 0;
        foreach (var point in history.Samples)
        {
            if (Series.Select(point) is not double value) continue;
            sum += value;
            max = Math.Max(value, max);
            count++;
        }
        Average = count == 0 ? "—" : $"{sum / count:N1}%";
        Peak = count == 0 ? "—" : $"{max:N1}%";
    }
}
