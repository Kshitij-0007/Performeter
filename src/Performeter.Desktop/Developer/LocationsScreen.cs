using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Performeter.Application.Developer;
using Performeter.Desktop.Shell;
using Serilog;

namespace Performeter.Desktop.Developer;

public abstract partial class LocationsScreen(
    string title, string icon, LocationKind kind, ILocations locations, ILogger logger)
    : Screen(title, icon, logger)
{
    [ObservableProperty] private List<string> paths = [];
    [ObservableProperty] private string? selectedPath;
    private bool updating;
    private bool loaded;

    public override Task RefreshAsync() => RunAsync(async token =>
    {
        if (!loaded) await ReloadAsync(null, token);
        else if (SelectedPath != null) await InspectAsync(SelectedPath, token);
    });

    protected abstract Task InspectAsync(string path, CancellationToken token);
    protected abstract void Reset();

    partial void OnSelectedPathChanged(string? value)
    {
        if (updating) return;
        Reset();
        if (value != null) _ = RefreshAsync();
    }

    [RelayCommand]
    private Task AddAsync() => RunAsync(async token =>
    {
        string[] chosen;
        if (kind == LocationKind.Log)
        {
            var files = new OpenFileDialog { Multiselect = true, Filter = "Log files|*.log;*.txt;*.jsonl|All files|*.*" };
            if (files.ShowDialog() != true) return;
            chosen = files.FileNames;
        }
        else
        {
            var folder = new OpenFolderDialog { Title = kind == LocationKind.Repository
                ? "Choose a trusted Git working tree" : "Choose workspace folder" };
            if (folder.ShowDialog() != true) return;
            chosen = [folder.FolderName];
        }

        await Task.Run(() =>
        {
            foreach (var path in chosen)
            {
                if (kind == LocationKind.Repository && !Path.Exists(Path.Combine(path, ".git")))
                {
                    throw new InvalidOperationException("Choose the root folder containing .git.");
                }
                locations.Add(kind, path);
            }
        }, token);
        await ReloadAsync(chosen[0], token);
    });

    [RelayCommand]
    private Task RemoveAsync() => RunAsync(async token =>
    {
        if (SelectedPath is not { } path) return;
        await Task.Run(() => locations.Remove(kind, path), token);
        await ReloadAsync(null, token);
    });

    private async Task ReloadAsync(string? selected, CancellationToken token)
    {
        var list = await Task.Run(() => locations.List(kind), token);
        updating = true;
        try
        {
            Reset();
            Paths = list;
            SelectedPath = list.FirstOrDefault(item => string.Equals(item, selected, StringComparison.OrdinalIgnoreCase))
                ?? list.FirstOrDefault();
            loaded = true;
        }
        finally
        {
            updating = false;
        }
        if (SelectedPath != null) await InspectAsync(SelectedPath, token);
    }
}
