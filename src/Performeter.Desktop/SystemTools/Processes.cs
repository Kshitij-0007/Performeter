using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Performeter.Application.SystemTools;
using Performeter.Core.SystemTools;
using Performeter.Desktop.Shell;
using Serilog;

namespace Performeter.Desktop.SystemTools;

public abstract partial class ProcessTable<T>(string title, string icon, ILogger logger, IProcesses processes,
    string[] filters, string initialSort, ListSortDirection order)
    : TableScreen<T>(title, icon, logger, filters, initialSort, order) where T : class
{
    protected IProcesses ProcessSource { get; } = processes;
    protected abstract ProcessIdentity Owner(T row);

    [RelayCommand]
    private Task EndAsync() => RunAsync(async token =>
    {
        if (SelectedRow is null)
        {
            Status = "Select a row first.";
            return;
        }
        var target = Owner(SelectedRow);
        if (target.Started is null || target.Id <= 4 || target.Id == Environment.ProcessId)
        {
            Status = "This process is protected or unavailable.";
            return;
        }
        if (!Confirm($"End {target.Name} (PID {target.Id})? Unsaved work may be lost.")) return;
        await Task.Run(() => ProcessSource.End(target), token);
        await LoadAsync(token);
        Status = $"Requested termination of {target.Name} (PID {target.Id}).";
    });
}

public sealed class Processes(IProcesses processes, ILogger logger)
    : ProcessTable<ProcessRow>("Processes", "\uE9D9", logger, processes,
        ["All processes", "Using CPU", "Over 100 MiB"], nameof(ProcessRow.MemoryMiB), ListSortDirection.Descending)
{
    protected override ProcessIdentity Owner(ProcessRow row) => row.Owner;
    protected override object Key(ProcessRow row) => row.Owner;
    protected override List<ProcessRow> Read(CancellationToken token) => ProcessSource.Snapshot(token);
    protected override bool Matches(ProcessRow row, string search, string filter) =>
        (row.Owner.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
         row.Owner.Id.ToString().Contains(search)) && filter switch
        {
            "Using CPU" => row.Cpu > 0,
            "Over 100 MiB" => row.MemoryMiB > 100,
            _ => true
        };
}

public sealed class Ports(IPorts ports, IProcesses processes, ILogger logger)
    : ProcessTable<PortRow>("Ports", "\uE968", logger, processes,
        ["All endpoints", "TCP", "UDP", "Listening", "Established"], nameof(PortRow.Port), ListSortDirection.Ascending)
{
    protected override ProcessIdentity Owner(PortRow row) => row.Owner;
    protected override object Key(PortRow row) => row;
    protected override List<PortRow> Read(CancellationToken token) => ports.Snapshot(token);
    protected override bool Matches(PortRow row, string search, string filter) =>
        $"{row.Owner.Name} {row.Owner.Id} {row.Port} {row.Address} {row.Remote} {row.State}"
            .Contains(search, StringComparison.OrdinalIgnoreCase) && filter switch
        {
            "TCP" or "UDP" => row.Protocol == filter,
            "Listening" => row.State is "Listen" or "Bound",
            "Established" => row.State == filter,
            _ => true
        };
}
