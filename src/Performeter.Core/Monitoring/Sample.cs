namespace Performeter.Core.Monitoring;

public sealed record Sample(
    DateTimeOffset Time, double? Cpu, double Memory, double? Gpu, double? Disk,
    double? Download, double? Upload, double TotalGiB);

public sealed record Thresholds(int Cpu = 90, int Memory = 90, int Gpu = 95, int Disk = 95)
{
    public bool IsValid => Valid(Cpu) && Valid(Memory) && Valid(Gpu) && Valid(Disk);

    private static bool Valid(int percent) => percent is >= 0 and <= 100;
}

public sealed record Alert(DateTimeOffset Time, string Metric, double Value, int Threshold);

public sealed class AlertDetector
{
    private const int RequiredSamples = 3;
    private readonly Dictionary<string, int> consecutive = new();

    public List<Alert> Evaluate(Sample sample, Thresholds thresholds)
    {
        var alerts = new List<Alert>();
        Check("CPU", sample.Cpu, thresholds.Cpu);
        Check("Memory", sample.Memory, thresholds.Memory);
        Check("GPU", sample.Gpu, thresholds.Gpu);
        Check("Disk", sample.Disk, thresholds.Disk);
        return alerts;

        void Check(string metric, double? value, int threshold)
        {
            if (threshold == 0 || value is null || value < threshold)
            {
                consecutive.Remove(metric);
                return;
            }

            var count = consecutive.GetValueOrDefault(metric) + 1;
            consecutive[metric] = count;
            if (count == RequiredSamples)
            {
                alerts.Add(new Alert(sample.Time, metric, value.Value, threshold));
            }
        }
    }
}
