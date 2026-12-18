using Performeter.Application.Developer;

namespace Performeter.Infrastructure.Developer;

public sealed class GitClient : IRepositoryClient
{
    public async Task<RepositoryState> InspectAsync(string path, CancellationToken token)
    {
        var status = await GitAsync(path, ["status", "--short", "--branch"], token);
        if (status.Code != 0) throw new InvalidOperationException("Select a trusted, accessible Git working tree.");

        var lines = status.Output.Split('\n', 2);
        var branch = lines[0].TrimStart('#', ' ').TrimEnd();
        var changes = lines.Length == 2 ? lines[1] : "Working tree clean";
        var history = await GitAsync(path, ["log", "-50", "--format=%h  %as  %s"], token);
        return new RepositoryState(branch, changes, history.Code == 0 ? history.Output : "No history available.");
    }

    public async Task<string> RunAsync(string path, GitAction action, CancellationToken token)
    {
        string[] args = action switch
        {
            GitAction.Fetch => ["fetch"],
            GitAction.Pull => ["pull", "--ff-only"],
            GitAction.Push => ["push"],
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        var result = await GitAsync(path, args, token);
        if (result.Code != 0)
        {
            throw new InvalidOperationException(
                $"Git {action} failed (exit {result.Code}). Check your upstream, credentials and working tree.");
        }
        return $"{action} completed.";
    }

    private static Task<ToolResult> GitAsync(string path, string[] args, CancellationToken token) =>
        ToolProcess.RunAsync("git", ["--no-optional-locks", "-c", "core.fsmonitor=false",
            "-c", "core.quotepath=false", .. args], token, directory: path);
}
