using Serilog;
using Serilog.Core;
using Serilog.Formatting.Json;

namespace Performeter.Infrastructure.Diagnostics;

public static class LocalFileLogging
{
    private const int RetainedFileCount = 14;
    private const long FileSizeLimitBytes = 10 * 1024 * 1024;

    public static Logger Create(string logDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory);
        Directory.CreateDirectory(logDirectory);

        return new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                new JsonFormatter(renderMessage: true),
                Path.Combine(logDirectory, "performeter-.jsonl"),
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: FileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: RetainedFileCount,
                shared: true)
            .CreateLogger();
    }
}
