using CommunityToolkit.Mvvm.Input;
using Performeter.Application.SystemTools;
using Performeter.Core.SystemTools;
using Performeter.Desktop.Shell;
using Serilog;

namespace Performeter.Desktop.SystemTools;

public sealed partial class Services(IServices services, ILogger logger)
    : TableScreen<ServiceRow>("Services", "\uE713", logger, ["All services", "Running", "Stopped"], nameof(ServiceRow.DisplayName))
{
    protected override List<ServiceRow> Read(CancellationToken token) => services.Snapshot();
    protected override object Key(ServiceRow row) => row.Name;
    protected override bool Matches(ServiceRow row, string search, string filter) =>
        (filter == Filters[0] || row.State == filter) &&
        $"{row.Name} {row.DisplayName}".Contains(search, StringComparison.OrdinalIgnoreCase);

    [RelayCommand]
    private Task ChangeAsync(string action) => RunAsync(async token =>
    {
        if (SelectedRow is not { } item)
        {
            Status = "Select a service first.";
            return;
        }
        if (!Confirm($"{action} {item.DisplayName} ({item.Name})?")) return;
        await Task.Run(() => services.SetRunningAsync(item.Name, action == "Start", token), token);
        await LoadAsync(token);
        Status = $"{item.DisplayName} updated.";
    });
}
