using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Performeter.Application.Monitoring;
using Performeter.Core.Monitoring;
using Performeter.Desktop.Shell;
using Serilog;

namespace Performeter.Desktop.Monitoring;

public sealed partial class Overview(MonitoringSession session, IHistory history, IMonitorSettings settings,
    Alerts alerts, ILogger logger) : Screen("Overview", "\uE80F", logger)
{
    private readonly List<Sample> samples = [];
    private static readonly int[] Minutes = [1, 5, 60, 1440];
    private static readonly Series[] TrafficLines =
    [
        new("Accent", item => item.Download),
        new("Ink", item => item.Upload)
    ];

    public Tile[] Tiles { get; } =
    [
        new("CPU", "\uE950", new Series("Accent", item => item.Cpu), _ => "Processor time"),
        new("MEMORY", "\uE964", new Series("Ink", item => item.Memory),
            item => $"{item.Memory * item.TotalGiB / 100:N1} of {item.TotalGiB:N1} GiB"),
        new("GPU", "\uE7F4", new Series("Amber", item => item.Gpu), _ => "Busiest engine"),
        new("DISK", "\uEDA2", new Series("Steel", item => item.Disk), _ => "Active time")
    ];

    public string[] Ranges { get; } = ["Last minute", "Last 5 minutes", "Last hour", "Last 24 hours"];
    [ObservableProperty] private int range;
    [ObservableProperty] private MonitorView view = MonitorView.Gauges;
    [ObservableProperty] private bool initialized;
    [ObservableProperty] private Plot? utilization;
    [ObservableProperty] private Plot? traffic;
    [ObservableProperty] private string download = "—";
    [ObservableProperty] private string upload = "—";
    [ObservableProperty] private string lastRead = "Collecting samples…";

    public Task InitializeAsync() => RunAsync(async token =>
    {
        try
        {
            View = await Task.Run(settings.ReadView, token);
            var saved = await Task.Run(settings.ReadThresholds, token);
            alerts.Load(saved);
            samples.AddRange(await Task.Run(() => history.ReadSince(
                DateTimeOffset.UtcNow - MonitoringSession.Retention), token));
        }
        finally
        {
            if (!alerts.Ready) alerts.Load(new Thresholds());
            Initialized = true;
        }
    });

    [RelayCommand]
    private async Task SelectViewAsync(MonitorView mode)
    {
        if (mode == View) return;
        View = mode;
        try
        {
            await Task.Run(() => settings.SaveView(mode));
        }
        catch (IOException error)
        {
            Logger.Warning(error, "Could not save monitor view");
            Status = "This view is active for this session only.";
        }
    }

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
        Utilization = new Plot(slice, start, duration, Tiles.Select(tile => tile.Series).ToArray(), 100);
        foreach (var tile in Tiles) tile.Update(current, Utilization);

        var peak = slice.Max(point => Math.Max(point.Download ?? 0, point.Upload ?? 0));
        Traffic = new Plot(slice, start, duration, TrafficLines, Math.Max(1024, peak * 1.1), true);
    }

    public static string Rate(double? bytes) => bytes switch
    {
        null => "—",
        >= 1048576 => $"{bytes / 1048576:N1} MiB/s",
        >= 1024 => $"{bytes / 1024:N1} KiB/s",
        _ => $"{bytes:N0} B/s"
    };
}
