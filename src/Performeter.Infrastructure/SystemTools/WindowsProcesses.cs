using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Performeter.Application.SystemTools;
using Performeter.Core.SystemTools;

namespace Performeter.Infrastructure.SystemTools;

public sealed class WindowsProcesses : IProcesses
{
    private Dictionary<ProcessIdentity, TimeSpan> previous = [];
    private long lastTimestamp;

    public List<ProcessRow> Snapshot(CancellationToken token)
    {
        var now = Stopwatch.GetTimestamp();
        var elapsed = Stopwatch.GetElapsedTime(lastTimestamp, now);
        var current = new Dictionary<ProcessIdentity, TimeSpan>();
        var rows = new List<ProcessRow>();
        var processes = Process.GetProcesses();
        try
        {
            foreach (var process in processes)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var identity = Identify(process);
                    double? cpu = null;
                    if (identity.Started.HasValue)
                    {
                        var used = process.TotalProcessorTime;
                        current[identity] = used;
                        if (previous.TryGetValue(identity, out var baseline))
                        {
                            cpu = ProcessPolicy.Usage(used - baseline, elapsed, Environment.ProcessorCount);
                        }
                    }
                    rows.Add(new ProcessRow(identity, cpu, process.WorkingSet64 / 1048576d));
                }
                catch (Exception error) when (error is InvalidOperationException or Win32Exception)
                {
                    // The process exited or Windows denied access during this snapshot.
                    continue;
                }
            }
        }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }
        previous = current;
        lastTimestamp = now;
        return rows;
    }

    internal static ProcessIdentity Identify(Process process)
    {
        var name = process.ProcessName;
        try
        {
            return new ProcessIdentity(process.Id, name, process.StartTime.ToFileTimeUtc());
        }
        catch (Win32Exception)
        {
            return new ProcessIdentity(process.Id, name, null);
        }
    }

    public void End(ProcessIdentity target)
    {
        const uint queryLimitedInformation = 0x1000;
        const uint terminate = 1;
        using var handle = OpenProcess(queryLimitedInformation | terminate, false, target.Id);
        if (handle.IsInvalid || !GetProcessTimes(handle, out var started, out _, out _, out _) ||
            !IsProcessCritical(handle, out bool critical))
        {
            throw new InvalidOperationException("The process has exited or Windows denied access.");
        }
        // Validate identity and terminate through the same open handle to avoid PID reuse races.
        if (!ProcessPolicy.MayEnd(target, Environment.ProcessId, started, critical))
        {
            throw new InvalidOperationException("The selected process has changed or is protected.");
        }
        if (!TerminateProcess(handle, 1)) throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int id);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessTimes(SafeProcessHandle handle, out long creation, out long exit,
        out long kernel, out long user);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool IsProcessCritical(SafeProcessHandle handle, out bool critical);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateProcess(SafeProcessHandle handle, uint exitCode);
}
