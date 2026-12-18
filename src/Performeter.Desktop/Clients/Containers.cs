using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Performeter.Application.Clients;
using Performeter.Desktop.Shell;
using Serilog;

namespace Performeter.Desktop.Clients;

public sealed partial class Containers(IContainerClient docker, ILogger logger) : Screen("Containers", "\uE7B8", logger)
{
    [ObservableProperty] private List<Container> items = [];
    [ObservableProperty] private Container? selected;

    [RelayCommand]
    public override Task RefreshAsync() => RunAsync(LoadAsync);

    private async Task LoadAsync(CancellationToken token)
    {
        var id = Selected?.Id;
        Items = await Task.Run(() => docker.ListAsync(token), token);
        Selected = Items.FirstOrDefault(item => item.Id == id);
    }

    [RelayCommand]
    private Task ChangeAsync(string operation) => RunAsync(async token =>
    {
        if (Selected is not { } item)
        {
            Status = "Select a Docker container first.";
            return;
        }
        var action = Enum.Parse<ContainerAction>(operation);
        if (!Confirm($"{action} container {item.Name} in your current Docker context?")) return;
        await Task.Run(() => docker.ChangeAsync(item.Id, action, token), token);
        await LoadAsync(token);
        Status = $"{action} completed for {item.Name}.";
    });
}
