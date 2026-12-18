using System.Runtime.Versioning;
using System.ServiceProcess;
using Performeter.Application.SystemTools;
using Performeter.Core.SystemTools;

namespace Performeter.Infrastructure.SystemTools;

[SupportedOSPlatform("windows")]
public sealed class WindowsServices : IServices
{
    public List<ServiceRow> Snapshot()
    {
        var all = ServiceController.GetServices();
        try
        {
            return all.Select(item => new ServiceRow(item.ServiceName, item.DisplayName, item.Status.ToString()))
                .OrderBy(item => item.DisplayName).ToList();
        }
        finally
        {
            foreach (var service in all) service.Dispose();
        }
    }

    public async Task SetRunningAsync(string name, bool running, CancellationToken token)
    {
        using var service = new ServiceController(name);
        var target = running ? ServiceControllerStatus.Running : ServiceControllerStatus.Stopped;
        if (service.Status == target) return;
        if (running) service.Start();
        else service.Stop(stopDependentServices: false);

        for (int attempt = 0; attempt < 60; attempt++)
        {
            await Task.Delay(500, token).ConfigureAwait(false);
            service.Refresh();
            if (service.Status == target) return;
        }
        throw new System.TimeoutException("Windows has not confirmed the service state. Refresh to check it.");
    }
}
