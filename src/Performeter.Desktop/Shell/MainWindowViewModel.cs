using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Performeter.Desktop.Monitoring;

namespace Performeter.Desktop.Shell;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly CancellationTokenSource lifetime = new();
    private readonly Overview overview;
    private Task? loop;
    [ObservableProperty] private Screen selected;

    public IReadOnlyList<Screen> Screens { get; }
    public Alerts Alerts { get; }
    public string Device => Environment.MachineName;

    public MainWindowViewModel(IEnumerable<Screen> screens, Overview overview, Alerts alerts)
    {
        Screens = screens.ToList();
        selected = this.overview = overview;
        Alerts = alerts;
    }

    public void Start() => loop ??= MonitorAsync(lifetime.Token);

    partial void OnSelectedChanged(Screen value)
    {
        if (value != null) _ = value.RefreshAsync();
    }

    [RelayCommand]
    private void OpenAlerts() => Selected = Alerts;

    private async Task MonitorAsync(CancellationToken token)
    {
        await overview.InitializeAsync();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        try
        {
            do
            {
                if (token.IsCancellationRequested) break;
                if (Selected?.AutoRefresh == true) _ = Selected.RefreshAsync();
                await overview.SampleAsync();
            } while (await timer.WaitForNextTickAsync(token));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Normal window close.
        }
    }

    public async Task StopAsync()
    {
        lifetime.Cancel();
        await Task.WhenAll(Screens.Select(page => page.StopAsync()).Append(loop ?? Task.CompletedTask));
        if (overview.SelectViewCommand.ExecutionTask is { } saveView) await saveView;
        lifetime.Dispose();
    }
}
