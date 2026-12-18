namespace Performeter.Core.SystemTools;

public sealed record ProcessIdentity(int Id, string Name, long? Started);
public sealed record ProcessRow(ProcessIdentity Owner, double? Cpu, double MemoryMiB);
public sealed record PortRow(string Protocol, string Address, int Port, string Remote, string State, ProcessIdentity Owner);
public sealed record ServiceRow(string Name, string DisplayName, string State);

public static class ProcessPolicy
{
    public static bool MayEnd(ProcessIdentity target, int currentId, long started, bool critical) =>
        target.Id > 4 && target.Id != currentId && target.Started == started && !critical;

    public static double? Usage(TimeSpan consumed, TimeSpan elapsed, int processors)
    {
        if (consumed < TimeSpan.Zero || elapsed <= TimeSpan.Zero || processors < 1) return null;
        return Math.Clamp(100 * (consumed / elapsed) / processors, 0, 100);
    }
}
