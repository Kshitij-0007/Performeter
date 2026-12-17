using System.ComponentModel;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using Performeter.Application.Monitoring;
using Performeter.Core.Monitoring;

namespace Performeter.Infrastructure.Monitoring;

public sealed class WindowsSampler : ISampler, IDisposable
{
    private readonly PerformanceQuery counters = new();
    private Dictionary<string, IPv4InterfaceStatistics> network = new();
    private long lastRead;

    public Sample Read()
    {
        var memory = new MemoryStatus { Size = Marshal.SizeOf<MemoryStatus>() };
        if (!GlobalMemoryStatusEx(ref memory))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        var (cpu, disk, gpu) = counters.Read();
        var (download, upload) = Traffic();
        return new Sample(DateTimeOffset.UtcNow, cpu, 100d * (1d - (double)memory.Available / memory.Total),
            gpu, disk, download, upload, memory.Total / 1073741824d);
    }

    private (double?, double?) Traffic()
    {
        var current = new Dictionary<string, IPv4InterfaceStatistics>();
        var now = Stopwatch.GetTimestamp();
        var elapsed = Stopwatch.GetElapsedTime(lastRead, now).TotalSeconds;
        double? down = null;
        double? up = null;

        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                adapter.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
            {
                continue;
            }
            try
            {
                var stats = adapter.GetIPv4Statistics();
                current[adapter.Id] = stats;
                if (network.TryGetValue(adapter.Id, out var before) && elapsed > 0)
                {
                    down = (down ?? 0) + Math.Max(0, stats.BytesReceived - before.BytesReceived) / elapsed;
                    up = (up ?? 0) + Math.Max(0, stats.BytesSent - before.BytesSent) / elapsed;
                }
            }
            catch (NetworkInformationException)
            {
                // Adapters can disappear between enumeration and the statistics call.
                current.Remove(adapter.Id);
            }
        }
        network = current;
        lastRead = now;
        return (down, up);
    }

    public void Dispose() => counters.Dispose();

    [StructLayout(LayoutKind.Sequential, Size = 64)]
    private struct MemoryStatus
    {
        public int Size;
        public uint Load;
        public ulong Total;
        public ulong Available;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
}
