namespace Performeter.Application.Developer;

public enum LocationKind { Repository, Log, Workspace }

public interface ILocations
{
    List<string> List(LocationKind kind);
    void Add(LocationKind kind, string path);
    void Remove(LocationKind kind, string path);
}

public enum GitAction { Fetch, Pull, Push }
public sealed record RepositoryState(string Branch, string Changes, string History);
public interface IRepositoryClient
{
    Task<RepositoryState> InspectAsync(string path, CancellationToken token);
    Task<string> RunAsync(string path, GitAction action, CancellationToken token);
}

public sealed record LogLine(string Level, string Text);
public interface ILogReader
{
    IReadOnlyList<LogLine> Read(string path, CancellationToken token);
}
