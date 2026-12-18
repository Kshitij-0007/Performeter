using Performeter.Core.SystemTools;

namespace Performeter.Application.SystemTools;

public interface IProcesses
{
    List<ProcessRow> Snapshot(CancellationToken token);
    void End(ProcessIdentity target);
}

public interface IPorts
{
    List<PortRow> Snapshot(CancellationToken token);
}

public interface IServices
{
    List<ServiceRow> Snapshot();
    Task SetRunningAsync(string name, bool running, CancellationToken token);
}
