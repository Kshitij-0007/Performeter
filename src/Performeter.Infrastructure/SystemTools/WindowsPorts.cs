using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using Performeter.Application.SystemTools;
using Performeter.Core.SystemTools;

namespace Performeter.Infrastructure.SystemTools;

public sealed class WindowsPorts : IPorts
{
    private const uint InsufficientBuffer = 122;
    private const int TcpOwnerPidAll = 5;
    private const int UdpOwnerPid = 1;
    private const int IPv4 = 2;
    private const int IPv6 = 23;

    public List<PortRow> Snapshot(CancellationToken token)
    {
        var result = new List<PortRow>();
        var owners = new Dictionary<int, ProcessIdentity>();
        var captured = DateTime.UtcNow.ToFileTimeUtc();
        foreach (var family in new[] { IPv4, IPv6 })
        {
            foreach (var tcp in new[] { true, false })
            {
                token.ThrowIfCancellationRequested();
                var table = ReadTable(family, tcp);
                int count = BitConverter.ToInt32(table);
                // Windows MIB owner-PID rows contain DWORD fields and raw network-order endpoints.
                var size = family == IPv4 ? (tcp ? 24 : 12) : (tcp ? 56 : 28);
                for (int index = 0; index < count; index++)
                {
                    var row = table.AsSpan(4 + index * size, size);
                    var id = BitConverter.ToInt32(row[^4..]);
                    if (!owners.TryGetValue(id, out var owner))
                    {
                        owner = Owner(id, captured);
                        owners.Add(id, owner);
                    }
                    result.Add(Decode(row, family == IPv6, tcp, owner));
                }
            }
        }
        return result;
    }

    private static ProcessIdentity Owner(int id, long captured)
    {
        if (id == 0) return new ProcessIdentity(0, "—", null);
        try
        {
            using var process = Process.GetProcessById(id);
            var owner = WindowsProcesses.Identify(process);
            return owner.Started > captured ? new ProcessIdentity(id, "Exited", null) : owner;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return new ProcessIdentity(id, "Unavailable", null);
        }
    }

    private static PortRow Decode(ReadOnlySpan<byte> row, bool ipv6, bool tcp, ProcessIdentity owner)
    {
        var endpoints = tcp && !ipv6 ? row[4..] : row;
        var local = Endpoint(endpoints, ipv6);
        if (!tcp) return new PortRow("UDP", local.Address.ToString(), local.Port, "—", "Bound", owner);

        var state = (TcpState)BitConverter.ToInt32(ipv6 ? row[48..] : row);
        var remote = state == TcpState.Listen ? "—" : Endpoint(endpoints[(ipv6 ? 24 : 8)..], ipv6).ToString();
        return new PortRow("TCP", local.Address.ToString(), local.Port, remote, state.ToString(), owner);
    }

    private static IPEndPoint Endpoint(ReadOnlySpan<byte> data, bool ipv6)
    {
        var address = ipv6 ? new IPAddress(data[..16], BitConverter.ToUInt32(data[16..])) : new IPAddress(data[..4]);
        return new IPEndPoint(address, BinaryPrimitives.ReadUInt16BigEndian(data[(ipv6 ? 20 : 4)..]));
    }

    private static byte[] ReadTable(int family, bool tcp)
    {
        uint size = 0;
        byte[]? buffer = null;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            uint code = tcp
                ? GetExtendedTcpTable(buffer, ref size, false, family, TcpOwnerPidAll, 0)
                : GetExtendedUdpTable(buffer, ref size, false, family, UdpOwnerPid, 0);
            if (code == 0 && buffer != null) return buffer;
            if (code != InsufficientBuffer) throw new Win32Exception((int)code);
            buffer = new byte[size];
        }
        throw new InvalidOperationException("The port table changed during capture. Refresh to retry.");
    }

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable([Out] byte[]? buffer, ref uint size, bool order,
        int family, int tableClass, uint reserved);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedUdpTable([Out] byte[]? buffer, ref uint size, bool order,
        int family, int tableClass, uint reserved);
}
