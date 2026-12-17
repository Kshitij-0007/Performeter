using System.Runtime.InteropServices;

namespace Performeter.Infrastructure.Monitoring;

internal sealed class PerformanceQuery : IDisposable
{
    private const uint DoubleFormat = 0x200;
    private const uint MoreData = 0x800007D2;
    private nint query;
    private nint cpu;
    private nint idle;
    private nint gpu;

    public (double? Cpu, double? Disk, double? Gpu) Read()
    {
        if (query == 0)
        {
            if (PdhOpenQueryW(null, 0, out query) != 0)
            {
                return default;
            }
            cpu = Add(@"\Processor(_Total)\% Processor Time");
            idle = Add(@"\PhysicalDisk(_Total)\% Idle Time");
            gpu = Add(@"\GPU Engine(*)\Utilization Percentage");
        }
        return PdhCollectQueryData(query) == 0
            ? (Percent(cpu), 100 - Percent(idle), BusiestEngine())
            : default;
    }

    private nint Add(string path) =>
        PdhAddEnglishCounterW(query, path, 0, out var counter) == 0 ? counter : 0;

    private static double? Percent(nint counter)
    {
        if (counter == 0 || PdhGetFormattedCounterValue(counter, DoubleFormat, out _, out var value) != 0 ||
            value.Status > 1 || !double.IsFinite(value.Number))
        {
            return null;
        }
        return Math.Clamp(value.Number, 0, 100);
    }

    private double? BusiestEngine()
    {
        uint bytes = 0;
        if (gpu == 0 || PdhGetFormattedCounterArrayW(gpu, DoubleFormat, ref bytes, out _, 0) != MoreData)
        {
            return null;
        }

        var buffer = Marshal.AllocHGlobal(checked((int)bytes));
        try
        {
            if (PdhGetFormattedCounterArrayW(gpu, DoubleFormat, ref bytes, out var count, buffer) != 0)
            {
                return null;
            }
            var totals = new Dictionary<string, double>();
            for (int i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<Item>(buffer + i * Marshal.SizeOf<Item>());
                if (item.Value.Status > 1 || !double.IsFinite(item.Value.Number))
                {
                    continue;
                }
                // Instances differ by PID. Sum clients of one engine before choosing the busiest.
                var name = Marshal.PtrToStringUni(item.Name) ?? "";
                var start = name.IndexOf("luid_", StringComparison.OrdinalIgnoreCase);
                var key = start < 0 ? name : name[start..];
                totals[key] = totals.GetValueOrDefault(key) + item.Value.Number;
            }
            return totals.Count == 0 ? null : Math.Clamp(totals.Values.Max(), 0, 100);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    public void Dispose()
    {
        if (query != 0)
        {
            PdhCloseQuery(query);
            query = 0;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Item
    {
        public nint Name;
        public Value Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Value
    {
        public uint Status;
        public double Number;
    }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhOpenQueryW(string? source, nuint context, out nint query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhAddEnglishCounterW(nint query, string path, nuint context, out nint handle);

    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(nint query);

    [DllImport("pdh.dll")]
    private static extern uint PdhGetFormattedCounterValue(nint counter, uint format, out uint type, out Value value);

    [DllImport("pdh.dll", ExactSpelling = true)]
    private static extern uint PdhGetFormattedCounterArrayW(nint counter, uint format, ref uint size, out uint count, nint data);

    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(nint query);
}
