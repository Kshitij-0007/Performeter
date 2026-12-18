using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using Performeter.Application.Developer;
using Serilog;

namespace Performeter.Desktop.Developer;

public sealed partial class LogViewer : LocationsScreen
{
    private readonly ILogReader reader;
    private IReadOnlyList<LogLine>? last;
    [ObservableProperty] private string search = "";
    [ObservableProperty] private string level = "All levels";
    [ObservableProperty] private bool follow = true;
    [ObservableProperty] private ICollectionView? entries;

    public LogViewer(ILocations locations, ILogReader reader, ILogger logger)
        : base("Logs", "\uE8A5", LocationKind.Log, locations, logger) => this.reader = reader;

    public string[] Levels { get; } = ["All levels", "Error", "Warning", "Info"];
    public override bool AutoRefresh => Follow && SelectedPath != null;

    partial void OnSearchChanged(string value) => Entries?.Refresh();
    partial void OnLevelChanged(string value) => Entries?.Refresh();

    protected override void Reset()
    {
        last = null;
        Entries = null;
    }

    protected override async Task InspectAsync(string path, CancellationToken token)
    {
        var lines = await Task.Run(() => reader.Read(path, token), token);
        if (last == lines || SelectedPath != path) return;
        last = lines;
        Entries = CollectionViewSource.GetDefaultView(lines);
        Entries.Filter = item => item is LogLine line && (Level == Levels[0] || line.Level == Level) &&
            line.Text.Contains(Search, StringComparison.OrdinalIgnoreCase);
    }
}
