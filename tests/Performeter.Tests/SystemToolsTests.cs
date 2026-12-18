using System.Net;
using System.Net.Sockets;
using Performeter.Core.SystemTools;
using Performeter.Infrastructure.SystemTools;
using Xunit;

namespace Performeter.Tests;

public sealed class SystemToolsTests
{
    [Fact]
    public void EndingRequiresMatchingIdentityAndNonCriticalTarget()
    {
        var target = new ProcessIdentity(50, "example", 123);
        Assert.True(ProcessPolicy.MayEnd(target, 51, 123, false));
        Assert.False(ProcessPolicy.MayEnd(target, 50, 123, false));
        Assert.False(ProcessPolicy.MayEnd(target, 51, 124, false));
        Assert.False(ProcessPolicy.MayEnd(target, 51, 123, true));
        Assert.False(ProcessPolicy.MayEnd(target with { Started = null }, 51, 123, false));
        Assert.False(ProcessPolicy.MayEnd(target with { Id = 4 }, 51, 123, false));
    }

    [Fact]
    public void CpuUsageAccountsForProcessorCountAndInvalidDeltas()
    {
        var second = TimeSpan.FromSeconds(1);
        Assert.Equal(25, ProcessPolicy.Usage(second, second, 4));
        Assert.Null(ProcessPolicy.Usage(-second, second, 4));
        Assert.Null(ProcessPolicy.Usage(second, TimeSpan.Zero, 4));
    }

    [Fact]
    public void WindowsTablesIdentifyTestListeners()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var tcp = new TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        using var udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var snapshot = new WindowsPorts().Snapshot(TestContext.Current.CancellationToken);
        Assert.Contains(snapshot, row => row.Owner.Id == Environment.ProcessId &&
            row.State == "Listen" && row.Port == ((IPEndPoint)tcp.LocalEndpoint).Port);
        Assert.Contains(snapshot, row => row.Owner.Id == Environment.ProcessId &&
            row.Protocol == "UDP" && row.Port == ((IPEndPoint)udp.Client.LocalEndPoint!).Port);
    }
}
