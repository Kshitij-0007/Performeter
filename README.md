# Performeter

Performeter is a native Windows desktop application for system performance monitoring and developer productivity. The roadmap includes performance metrics, processes, ports, application logs, and local Git repositories. Phase 1 delivers the application shell and development foundation. Standalone distribution through Inno Setup is planned for a later milestone.

## Build and run locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) for your Windows architecture. Use a Windows 10 or Windows 11 release listed in the [.NET 10 operating system support matrix](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md). Dependency restore requires access to NuGet.org or a package cache with the required dependencies. An IDE is optional.

From the repository root, run the following in PowerShell.

```powershell
dotnet restore Performeter.sln
dotnet build Performeter.sln --no-restore
dotnet test Performeter.sln --no-build
dotnet run --project src/Performeter.Desktop --no-build
```

Running the desktop project opens the WPF shell in an interactive Windows session. The application writes rolling JSON logs to `%LOCALAPPDATA%\Performeter\Logs`.

## Solution layout

| Project | Responsibility |
| --- | --- |
| `Performeter.Core` | Domain models and rules |
| `Performeter.Application` | Use cases and interfaces for infrastructure |
| `Performeter.Infrastructure` | File logging and future operating system and persistence adapters |
| `Performeter.Desktop` | WPF views, view models, app lifecycle, and dependency injection |
| `Performeter.Tests` | xUnit tests for the application layers |

Desktop references Application and Infrastructure. Infrastructure references Application, and Application references Core. Core has no project dependencies. Desktop resolves the main window and its view model through Microsoft.Extensions.DependencyInjection.
