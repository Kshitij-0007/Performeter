using System.Text.Json;
using Performeter.Infrastructure.Diagnostics;
using Xunit;

namespace Performeter.Tests.Diagnostics;

public sealed class LocalFileLoggingTests
{
    [Fact]
    public void Create_WritesStructuredEventsAndReleasesFileOnDispose()
    {
        using var workspace = new TemporaryDirectory();
        var logDirectory = Path.Combine(workspace.Path, "Logs");

        using (var logger = LocalFileLogging.Create(logDirectory))
        {
            logger.Information("Performeter exited with code {ExitCode}", 0);
        }

        var logFile = Assert.Single(Directory.EnumerateFiles(logDirectory, "performeter-*.jsonl"));
        using var stream = File.Open(logFile, FileMode.Open, FileAccess.Read, FileShare.None);
        using var entry = JsonDocument.Parse(stream);
        Assert.Equal("Information", entry.RootElement.GetProperty("Level").GetString());
        Assert.Equal(0, entry.RootElement.GetProperty("Properties").GetProperty("ExitCode").GetInt32());
    }

    [Fact]
    public void Create_FailsWhenLogDirectoryIsAlreadyAFile()
    {
        using var workspace = new TemporaryDirectory();
        var logDirectory = Path.Combine(workspace.Path, "Logs");
        File.WriteAllText(logDirectory, "Existing data");

        Assert.Throws<IOException>(() => LocalFileLogging.Create(logDirectory));
        Assert.Equal("Existing data", File.ReadAllText(logDirectory));
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("PerformeterTests-").FullName;

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
