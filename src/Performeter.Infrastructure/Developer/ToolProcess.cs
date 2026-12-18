using System.Diagnostics;
using System.Text;

namespace Performeter.Infrastructure.Developer;

internal sealed record ToolResult(int Code, string Output, string Error);

internal static class ToolProcess
{
    private const int OutputLimit = 512 * 1024;

    public static async Task<ToolResult> RunAsync(string tool, IEnumerable<string> arguments,
        CancellationToken token, string? input = null, string? directory = null)
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "tools", "grpcurl.exe");
        var executable = tool == "grpcurl" && File.Exists(bundled) ? bundled : FindExecutable(tool);

        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = directory ?? AppContext.BaseDirectory,
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        start.Environment["GCM_INTERACTIVE"] = "Never";
        foreach (var argument in arguments) start.ArgumentList.Add(argument);

        token.ThrowIfCancellationRequested();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start {tool}.");
        using var cancellation = timeout.Token.Register(() =>
        {
            try
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException) when (process.HasExited)
            {
                // Exited between the check and termination.
            }
        });

        try
        {
            var output = ReadAsync(process.StandardOutput, timeout.Token);
            var error = ReadAsync(process.StandardError, timeout.Token);
            if (input != null) await process.StandardInput.WriteAsync(input.AsMemory(), timeout.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
            return new ToolResult(process.ExitCode, await output, await error);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new TimeoutException($"{tool} took longer than one minute.");
        }
    }

    private static string FindExecutable(string tool) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator).Select(folder => folder.Trim().Trim('"'))
            .Where(Path.IsPathFullyQualified)
            .Select(folder => Path.Combine(folder, tool + ".exe"))
            .FirstOrDefault(File.Exists) ?? throw new InvalidOperationException($"Install {tool} and add it to PATH.");

    private static async Task<string> ReadAsync(StreamReader reader, CancellationToken token)
    {
        var output = new StringBuilder();
        var buffer = new char[8192];
        bool truncated = false;
        int read;
        while ((read = await reader.ReadAsync(buffer.AsMemory(), token)) > 0)
        {
            var count = Math.Min(read, OutputLimit - output.Length);
            output.Append(buffer, 0, count);
            truncated |= count < read;
        }
        if (truncated) output.AppendLine().Append("[Output truncated]");
        return output.ToString().TrimEnd();
    }
}
