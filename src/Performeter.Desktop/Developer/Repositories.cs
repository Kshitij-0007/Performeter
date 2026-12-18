using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Performeter.Application.Developer;
using Serilog;

namespace Performeter.Desktop.Developer;

public sealed partial class Repositories(ILocations locations, IRepositoryClient client, ILogger logger)
    : LocationsScreen("Repositories", "\uE8D5", LocationKind.Repository, locations, logger)
{
    [ObservableProperty] private RepositoryState? repository;

    protected override void Reset() => Repository = null;

    protected override async Task InspectAsync(string path, CancellationToken token)
    {
        var snapshot = await Task.Run(() => client.InspectAsync(path, token), token);
        if (SelectedPath == path) Repository = snapshot;
    }

    [RelayCommand]
    private Task GitAsync(string operation) => RunAsync(async token =>
    {
        if (SelectedPath is not { } path || Repository == null)
        {
            Status = "Select a Git repository first.";
            return;
        }

        var action = Enum.Parse<GitAction>(operation);
        var detail = action switch
        {
            GitAction.Pull => "Fast-forward the current branch from its upstream?",
            GitAction.Push => "Publish commits to the configured remote?",
            _ => "Fetch updates from the configured remote?"
        };
        if (!Confirm($"{detail}\n\n{path}\n{Repository.Branch}")) return;
        Status = await Task.Run(() => client.RunAsync(path, action, token), token);
        await InspectAsync(path, token);
    });
}
