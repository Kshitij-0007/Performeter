using CommunityToolkit.Mvvm.ComponentModel;
using Performeter.Application.Monitoring;
using Performeter.Core.Monitoring;
using Performeter.Desktop.Shell;
using Serilog;

namespace Performeter.Desktop.Monitoring;

public sealed record Tile(string Label, string Icon, string Color, string Value, string Detail, Plot Plot);

public sealed partial class Overview(MonitoringSession session, IHistory history, Alerts alerts, ILogger logger)
    : Screen("Overview", "\uE80F", logger)
{
    private readonly List<Sample> samples = [];
    private static readonly int[] Minutes = [1, 5, 60, 1440];

    public string[] Ranges { get; } = ["Last minute", "Last 5 minutes", "Last hour", "Last 24 hours"];
    [ObservableProperty] private int range;
    [ObservableProperty] private Tile[] tiles = [];
    [ObservableProperty] private Plot? utilization;
    [ObservableProperty] private Plot? traffic;
    [ObservableProperty] private string download = "—";
    [ObservableProperty] private string upload = "—";
    [ObservableProperty] private string lastRead = "Collecting samples…";

    public Task InitializeAsync() => RunAsync(async token =>
    {
        try
        {
            var saved = await Task.Run(() => history.ReadThresholds(), token);
            alerts.Load(saved);
            samples.AddRange(await Task.Run(() => history.ReadSince(
                DateTimeOffset.UtcNow - MonitoringSession.Retention), token));
        }
        finally
        {
            if (!alerts.Ready) alerts.Load(new Thresholds());
        }
    });

    public Task SampleAsync() => RunAsync(async token =>
    {
        var limits = alerts.Limits;
        var reading = await Task.Run(() => session.Tick(limits), token);
        Status = reading.StorageError ?? "";
        foreach (var alert in reading.Alerts) alerts.Add(alert);
        var sample = reading.Current;
        samples.RemoveAll(item => item.Time < sample.Time - MonitoringSession.Retention || item.Time >= sample.Time);
        samples.Add(sample);
        LastRead = $"Updated {sample.Time.LocalDateTime:T}";
        Download = Rate(sample.Download);
        Upload = Rate(sample.Upload);
        Redraw();
    });

    partial void OnRangeChanged(int value) => Redraw();

    private void Redraw()
    {
        if (samples.Count == 0 || Range < 0) return;
        var current = samples[^1];
        var duration = TimeSpan.FromMinutes(Minutes[Range]);
        var start = current.Time - duration;
        var slice = samples.Where(point => point.Time >= start).ToArray();
        var cpu = new Series("#3564ED", item => item.Cpu);
        var ram = new Series("#08A38B", item => item.Memory);
        var gpu = new Series("#9362E3", item => item.Gpu);
        var disk = new Series("#E88832", item => item.Disk);

        Tiles =
        [
            Card("CPU", "\uE950", cpu, "Processor time"),
            Card("Memory", "\uE964", ram, $"{current.Memory * current.TotalGiB / 100:N1} of {current.TotalGiB:N1} GiB"),
            Card("GPU", "\uE7F4", gpu, "Busiest engine"),
            Card("Disk", "\uEDA2", disk, "Active time")
        ];
        Utilization = new Plot(slice, start, duration, [cpu, ram, gpu, disk], 100);
        var peak = slice.Max(point => Math.Max(point.Download ?? 0, point.Upload ?? 0));
        Traffic = new Plot(slice, start, duration,
            [new Series(cpu.Color, item => item.Download), new Series(ram.Color, item => item.Upload)],
            Math.Max(1024, peak * 1.1), true);

        Tile Card(string label, string icon, Series series, string detail)
        {
            var value = series.Select(current);
            return new Tile(label, icon, series.Color, value is null ? "—" : $"{value:N1}%",
                value is null ? "Waiting for counter" : detail, new Plot(slice, start, duration, [series], 100));
        }
    }

    public static string Rate(double? bytes) => bytes switch
    {
        null => "—",
        >= 1048576 => $"{bytes / 1048576:N1} MiB/s",
        >= 1024 => $"{bytes / 1024:N1} KiB/s",
        _ => $"{bytes:N0} B/s"
    };
}
