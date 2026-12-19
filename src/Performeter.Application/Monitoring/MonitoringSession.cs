using Performeter.Core.Monitoring;

namespace Performeter.Application.Monitoring;

public interface ISampler
{
    Sample Read();
}

public interface IHistory
{
    List<Sample> ReadSince(DateTimeOffset since);
    void Record(Sample sample, DateTimeOffset cutoff);
}

public enum MonitorView { Gauges, Charts }

public interface IMonitorSettings
{
    MonitorView ReadView();
    void SaveView(MonitorView view);
    Thresholds ReadThresholds();
    void SaveThresholds(Thresholds thresholds);
}

public sealed record Reading(Sample Current, List<Alert> Alerts, string? StorageError);

public sealed class MonitoringSession(ISampler sampler, IHistory history)
{
    public static readonly TimeSpan Retention = TimeSpan.FromDays(1);
    private static readonly TimeSpan SaveInterval = TimeSpan.FromSeconds(10);
    private DateTimeOffset lastWrite;
    private AlertDetector detector = new();
    private Thresholds? previous;

    public Reading Tick(Thresholds thresholds)
    {
        var sample = sampler.Read();
        if (thresholds != previous)
        {
            detector = new AlertDetector();
            previous = thresholds;
        }

        string? error = null;
        if (sample.Time - lastWrite >= SaveInterval || sample.Time < lastWrite)
        {
            try
            {
                history.Record(sample, sample.Time - Retention);
                lastWrite = sample.Time;
            }
            catch (IOException)
            {
                error = "History storage unavailable. Live readings are still active.";
            }
        }

        return new Reading(sample, detector.Evaluate(sample, thresholds), error);
    }
}
