using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Performeter.Application.Developer;
using Serilog;

namespace Performeter.Desktop.Developer;

public sealed partial class Workspaces(ILocations locations, ILogger logger)
    : LocationsScreen("Workspaces", "\uE8B7", LocationKind.Workspace, locations, logger)
{
    [ObservableProperty] private string[] folders = [];

    protected override void Reset() => Folders = [];

    protected override async Task InspectAsync(string path, CancellationToken token)
    {
        var folders = await Task.Run(() => Directory.GetDirectories(path).Order().ToArray(), token);
        if (SelectedPath == path) Folders = folders;
    }

    [RelayCommand]
    private Task OpenAsync(string? path) => RunAsync(token => Task.Run(() =>
    {
        if (path == null || !Directory.Exists(path)) throw new DirectoryNotFoundException();
        using var explorer = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }, token));
}
