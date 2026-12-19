# Performeter

Performeter is a native Windows desktop toolkit for monitoring a workstation and working with local projects. It runs as the signed-in user. All three Windows x64 packages include the .NET 10 desktop runtime and grpcurl.

## Download for Windows x64

- **[Download Performeter.exe](https://github.com/Kshitij-0007/Performeter/releases/latest/download/Performeter.exe)** — Double-click this file to run without installing. On first launch the runtime extracts its files into a local cache.
- [Windows installer](https://github.com/Kshitij-0007/Performeter/releases/latest/download/Performeter-Setup-win-x64.exe) — Install for the current user with a Start menu shortcut.
- [Portable ZIP](https://github.com/Kshitij-0007/Performeter/releases/latest/download/Performeter-portable-win-x64.zip) — Extract the entire archive and open the enclosed `Performeter.exe`. Keep the extracted files together.

See the [latest release](https://github.com/Kshitij-0007/Performeter/releases/latest) for release notes and SHA-256 checksums.

All three builds use the same data in your Windows profile. See the [supported Windows versions for .NET 10](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md).

## Tools

| Screen | How to use it |
| --- | --- |
| Overview | Switch between **Gauges** and **Charts**. The app remembers your choice. Dials show current CPU, physical memory, busiest GPU engine and disk active time as percentages. The history range controls the averages, peaks and graphs. Missing counters display a dash. Network totals cover active adapters except loopback and tunnels. |
| Alerts | Save percentage limits. After three consecutive high readings, a banner appears across the app. Each metric rearms on recovery. A zero threshold disables it. The screen lists up to 200 events from the current session. |
| Processes | Search by name or PID, filter, and sort by a column heading. CPU usage requires two readings and access to CPU time. Pause live updates to keep the table still. |
| Ports | Inspect IPv4 and IPv6 TCP connections, listeners and bound UDP sockets. Ending an owner from this screen ends its entire process after confirmation. |
| Services | Search, filter, start or stop Windows services. Windows enforces the current account's access rights. Stopping dependent services automatically is disabled. |
| Logs | Add one or more UTF-8 files and select a source. Live updates follow the selected file. Filter by text or severity. The view reads the last 512 KiB and shows up to 2,000 recent lines, newest first. |
| Repositories | Add trusted working-tree roots. View the branch, changes and 50 recent commits. Confirm fetch, fast-forward-only pull or push. Requires Git on PATH with the upstream and authentication already configured. |
| Workspaces | Save development folders and open them or their immediate subfolders in File Explorer. Forget removes a saved path from the list. |
| Containers | List, start, stop or restart containers in the current Docker context. Requires the Docker CLI on PATH and a running engine. |
| REST client | Send HTTP requests with optional headers and a UTF-8 body. The default body media type is JSON. View status, time, headers and up to 1 MiB of response text. Redirects are displayed directly. |
| gRPC client | Enter a host and port. Leave the RPC empty to list reflected services, or enter `package.Service/Method` and a JSON message. TLS is enabled by default. The server must support reflection. |
| Local assistant | Start LM Studio's local server, load a model, then enter its numeric loopback URL ending in `/v1/chat/completions` and model identifier. Optional environment variables `PERFORMETER_LM_ENDPOINT` and `PERFORMETER_LM_MODEL` prefill these fields. The last 20 chat messages supply context. |

## Local data

Performeter samples approximately every two seconds while running. SQLite stores one reading about every ten seconds, with 24-hour retention, in `%LOCALAPPDATA%\Performeter\performeter.db`. It also stores alert limits and the paths you save. Log contents, chat messages and request bodies stay in memory. Serilog writes rolling diagnostics to `%LOCALAPPDATA%\Performeter\Logs`. Uninstalling preserves user data.

## Build and test

Use Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), Git and NuGet access. The development build resolves [grpcurl](https://github.com/fullstorydev/grpcurl) through PATH. From the repository root in PowerShell, run

```powershell
dotnet restore Performeter.sln
dotnet build Performeter.sln --no-restore
dotnet test Performeter.sln --no-build
dotnet run --project src/Performeter.Desktop --no-build
```

The xUnit suite exercises monitoring and retention, alert behavior, Windows sockets, process safety, log handling, saved locations, Git inspection and client validation. Run on Windows for the operating system checks.

## Package for Windows

To build only the standalone `artifacts/Performeter.exe` with the .NET 10 SDK, run this in PowerShell from the repository root.

```powershell
./installer/Build.ps1 -StandaloneOnly
```

To produce all three packages, install [Inno Setup 6](https://jrsoftware.org/inno-setup/downloads) and put its compiler on PATH or specify its location.

```powershell
./installer/Build.ps1 -Compiler 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

The script publishes self-contained Release builds, verifies the pinned Windows grpcurl archive against its SHA-256 digest, bundles the executable with its license, and writes the packages to `artifacts/`. To reuse a downloaded archive, pass `-GrpcurlArchive` with the path to `grpcurl_1.9.4_windows_x86_64.zip`.

## Architecture

- **Core** owns domain records, alert detection, log classification and process policy.
- **Application** defines the system and developer tool contracts and coordinates sampling, retention and alerts.
- **Infrastructure** implements Windows APIs, SQLite migrations, external clients and Serilog file logging.
- **Desktop** composes services with Microsoft.Extensions.DependencyInjection. WPF views bind to MVVM view models. Sampling continues across screens while live tables refresh on demand.
- **Tests** covers domain rules and infrastructure boundaries with xUnit.
