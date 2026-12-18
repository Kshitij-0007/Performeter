using System.Text;
using Performeter.Application.Developer;
using Performeter.Core.Developer;

namespace Performeter.Infrastructure.Developer;

public sealed class LogReader : ILogReader
{
    private const int MaxBytes = 512 * 1024;
    private const int MaxLines = 2000;
    private string? cachedPath;
    private DateTime lastWrite;
    private long lastLength;
    private IReadOnlyList<LogLine> cache = [];

    public IReadOnlyList<LogLine> Read(string path, CancellationToken token)
    {
        var file = new FileInfo(path);
        if (path == cachedPath && file.LastWriteTimeUtc == lastWrite && file.Length == lastLength) return cache;

        using var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        long length = stream.Length;
        var bytes = new byte[Math.Min(length, MaxBytes)];
        stream.Position = length - bytes.Length;
        stream.ReadExactly(bytes);
        token.ThrowIfCancellationRequested();
        var lines = Encoding.UTF8.GetString(bytes).Split('\n');
        int first = Math.Max(length > bytes.Length ? 1 : 0, lines.Length - MaxLines);
        var result = new List<LogLine>();
        for (int i = lines.Length - 1; i >= first; i--)
        {
            var text = lines[i].TrimEnd('\r');
            if (text.Length > 0) result.Add(new LogLine(LogLevel.Classify(text), text));
        }
        cachedPath = path;
        lastWrite = file.LastWriteTimeUtc;
        lastLength = length;
        cache = result;
        return result;
    }
}
