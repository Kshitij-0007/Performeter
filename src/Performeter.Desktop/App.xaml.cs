using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Performeter.Application.Monitoring;
using Performeter.Infrastructure.Storage;
using Performeter.Infrastructure.Monitoring;
using Performeter.Application.SystemTools;
using Performeter.Infrastructure.SystemTools;
using Performeter.Desktop.SystemTools;
using Performeter.Application.Developer;
using Performeter.Infrastructure.Developer;
using Performeter.Desktop.Developer;
using Performeter.Application.Clients;
using Performeter.Infrastructure.Clients;
using Performeter.Desktop.Clients;
using Performeter.Desktop.Shell;
using Performeter.Desktop.Monitoring;
using Performeter.Infrastructure.Diagnostics;
using Serilog;
using Serilog.Core;

namespace Performeter.Desktop;

public partial class App : System.Windows.Application
{
    private const int FailureExitCode = 1;
    private Logger? logger;
    private ServiceProvider? serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        try
        {
            base.OnStartup(e);

            var localAppData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(localAppData))
            {
                throw new InvalidOperationException("The local application data directory is unavailable.");
            }

            logger = LocalFileLogging.Create(Path.Combine(localAppData, "Performeter", "Logs"));
            serviceProvider = new ServiceCollection()
                .AddSingleton<ILogger>(logger)
                .AddSingleton(new LocalDatabase(Path.Combine(localAppData, "Performeter", "performeter.db")))
                .AddSingleton<IHistory>(provider => provider.GetRequiredService<LocalDatabase>())
                .AddSingleton<IMonitorSettings>(provider => provider.GetRequiredService<LocalDatabase>())
                .AddSingleton<ISampler, WindowsSampler>()
                .AddSingleton<MonitoringSession>()
                .AddSingleton<Overview>()
                .AddSingleton<Alerts>()
                .AddSingleton<Screen>(provider => provider.GetRequiredService<Overview>())
                .AddSingleton<IProcesses, WindowsProcesses>()
                .AddSingleton<IPorts, WindowsPorts>()
                .AddSingleton<IServices, WindowsServices>()
                .AddSingleton<Screen, Processes>()
                .AddSingleton<Screen, Ports>()
                .AddSingleton<Screen, Services>()
                .AddSingleton<Screen>(provider => provider.GetRequiredService<Alerts>())
                .AddSingleton<ILocations>(provider => provider.GetRequiredService<LocalDatabase>())
                .AddSingleton<ILogReader, LogReader>()
                .AddSingleton<IRepositoryClient, GitClient>()
                .AddSingleton<Screen, LogViewer>()
                .AddSingleton<Screen, Repositories>()
                .AddSingleton<Screen, Workspaces>()
                .AddSingleton<IWebClient, WebClient>()
                .AddSingleton<IGrpcClient, GrpcClient>()
                .AddSingleton<IContainerClient, DockerClient>()
                .AddSingleton<Screen, Containers>()
                .AddSingleton<Screen, Rest>()
                .AddSingleton<Screen, Grpc>()
                .AddSingleton<Screen, Assistant>()
                .AddSingleton<MainWindowViewModel>()
                .AddSingleton<MainWindow>()
                .BuildServiceProvider(new ServiceProviderOptions
                {
                    ValidateOnBuild = true,
                    ValidateScopes = true
                });

            MainWindow = serviceProvider.GetRequiredService<MainWindow>();
            MainWindow.Show();
            logger.Information("Performeter started");
        }
        catch (Exception exception)
        {
            ReportFatalError(exception, "Performeter failed to start");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException -= OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;

        using var activeLogger = logger;
        try
        {
            serviceProvider?.Dispose();
            base.OnExit(e);
            activeLogger?.Information("Performeter exited with code {ExitCode}", e.ApplicationExitCode);
        }
        catch (Exception exception)
        {
            LogFatal(exception, "Performeter failed during shutdown");
            e.ApplicationExitCode = FailureExitCode;
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        ReportFatalError(e.Exception, "Unhandled UI exception");
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        LogFatal(e.ExceptionObject as Exception, "Unhandled process exception");
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        logger?.Error(e.Exception, "An unobserved task failed");
        e.SetObserved();
    }

    private void ReportFatalError(Exception exception, string message)
    {
        LogFatal(exception, message);
        MessageBox.Show(
            "Performeter encountered an unexpected error and will close.",
            "Performeter",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        Shutdown(FailureExitCode);
    }

    private void LogFatal(Exception? exception, string message)
    {
        if (logger is { } activeLogger)
        {
            activeLogger.Fatal(exception, "{Failure}", message);
        }
        else
        {
            Trace.TraceError("{0}{1}{2}", message, Environment.NewLine, exception);
        }
    }
}
