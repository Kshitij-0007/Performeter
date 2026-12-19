using System.ComponentModel;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;

namespace Performeter.Desktop.Shell;

public abstract partial class Screen(string title, string icon, ILogger logger) : ObservableObject
{
    [ObservableProperty] private string status = "";
    [ObservableProperty] private bool busy;
    private CancellationTokenSource? operation;
    private Task running = Task.CompletedTask;

    protected ILogger Logger { get; } = logger;
    public string Title { get; } = title;
    public string Heading { get; } = title.ToUpperInvariant();
    public string Icon { get; } = icon;
    public virtual bool AutoRefresh => false;
    public virtual Task RefreshAsync() => Task.CompletedTask;

    protected Task RunAsync(Func<CancellationToken, Task> action, bool clearStatus = true)
    {
        if (Busy) return running;
        running = ExecuteAsync(action, clearStatus);
        return running;
    }

    private async Task ExecuteAsync(Func<CancellationToken, Task> action, bool clearStatus)
    {
        Busy = true;
        if (clearStatus) Status = "";
        using var source = new CancellationTokenSource();
        operation = source;
        try
        {
            await action(source.Token);
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested)
        {
            Status = "Cancelled.";
        }
        catch (Exception error)
        {
            // Requests, Git errors and paths can contain credentials. Log only the failure category.
            Logger.Warning("{Tool} failed with {ErrorType}", Title, error.GetType().Name);
            Status = error switch
            {
                InvalidOperationException or ArgumentException or TimeoutException => error.Message,
                System.Text.Json.JsonException => "Invalid JSON. Check the request or service response.",
                System.Net.Http.HttpRequestException => "Connection failed. Check the endpoint and TLS settings.",
                OperationCanceledException => "The request timed out.",
                FormatException => "Check the request format and headers.",
                UnauthorizedAccessException or Win32Exception { NativeErrorCode: 5 } => "Access denied by Windows.",
                FileNotFoundException or DirectoryNotFoundException => "The selected path is unavailable.",
                IOException => "Could not read or write the selected file.",
                _ => "Operation failed. Check access and try again."
            };
        }
        finally
        {
            operation = null;
            Busy = false;
        }
    }

    [RelayCommand]
    private void Cancel() => operation?.Cancel();

    public Task StopAsync()
    {
        Cancel();
        return running;
    }

    protected static bool Confirm(string message) =>
        MessageBox.Show(System.Windows.Application.Current.MainWindow, message, "Performeter",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
}
