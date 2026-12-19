using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Performeter.Application.Monitoring;
using Performeter.Core.Monitoring;
using Performeter.Desktop.Shell;
using Serilog;

namespace Performeter.Desktop.Monitoring;

public sealed partial class Alerts(IMonitorSettings settings, ILogger logger) : Screen("Alerts", "\uEA8F", logger)
{
    [ObservableProperty] private string cpu = "";
    [ObservableProperty] private string memory = "";
    [ObservableProperty] private string gpu = "";
    [ObservableProperty] private string disk = "";
    [ObservableProperty] private string notice = "";
    [ObservableProperty] private bool ready;

    public Thresholds Limits { get; private set; } = new();
    public ObservableCollection<Alert> Events { get; } = [];

    public void Load(Thresholds limits)
    {
        Limits = limits;
        Cpu = limits.Cpu.ToString();
        Memory = limits.Memory.ToString();
        Gpu = limits.Gpu.ToString();
        Disk = limits.Disk.ToString();
        Ready = true;
    }

    public void Add(Alert alert)
    {
        Events.Insert(0, alert);
        if (Events.Count > 200) Events.RemoveAt(Events.Count - 1);
        Notice = $"{alert.Metric} at {alert.Value:N0}%  •  {alert.Time.LocalDateTime:t}";
    }

    [RelayCommand]
    private void Dismiss() => Notice = "";

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async token =>
    {
        if (!int.TryParse(Cpu, out int cpu) || !int.TryParse(Memory, out int memory) ||
            !int.TryParse(Gpu, out int gpu) || !int.TryParse(Disk, out int disk) ||
            !new Thresholds(cpu, memory, gpu, disk).IsValid)
        {
            Status = "Enter a whole number from 0 to 100 for each threshold.";
            return;
        }

        var limits = new Thresholds(cpu, memory, gpu, disk);
        await Task.Run(() => settings.SaveThresholds(limits), token);
        Limits = limits;
        Status = "Alert thresholds saved.";
    });
}
