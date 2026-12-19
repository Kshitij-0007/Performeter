using Performeter.Application.Monitoring;
using Performeter.Core.Monitoring;
using Performeter.Infrastructure.Storage;
using Performeter.Infrastructure.Monitoring;
using Xunit;

namespace Performeter.Tests;

public sealed class MonitoringTests
{
    private static readonly Sample Reading = new(DateTimeOffset.FromUnixTimeSeconds(100), 95, 50, null, 10, 50, 20, 8);

    [Fact]
    public void AlertsRequireThreeSamplesAndResetOnRecovery()
    {
        var detector = new AlertDetector();
        var limits = new Thresholds();
        Assert.Empty(detector.Evaluate(Reading, limits));
        Assert.Empty(detector.Evaluate(Reading, limits));
        Assert.Equal("CPU", Assert.Single(detector.Evaluate(Reading, limits)).Metric);
        Assert.Empty(detector.Evaluate(Reading, limits));
        Assert.Empty(detector.Evaluate(Reading with { Cpu = null }, limits));
        Assert.Empty(detector.Evaluate(Reading, limits));
        Assert.Empty(detector.Evaluate(Reading, limits));
        Assert.Single(detector.Evaluate(Reading, limits));
    }

    [Fact]
    public void HistorySurvivesReopeningAndExpiresOldSamples()
    {
        var file = Path.GetTempFileName();
        try
        {
            var db = new LocalDatabase(file);
            var later = Reading with { Time = Reading.Time.AddDays(2) };
            db.Record(Reading, DateTimeOffset.UnixEpoch);
            db.Record(later, later.Time.AddDays(-1));
            db.SaveThresholds(new Thresholds(Cpu: 0));
            var reopened = new LocalDatabase(file);
            Assert.Equal(later, Assert.Single(reopened.ReadSince(DateTimeOffset.UnixEpoch)));
            Assert.Equal(0, reopened.ReadThresholds().Cpu);
            Assert.Throws<ArgumentOutOfRangeException>(() => db.SaveThresholds(new Thresholds(101)));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(file);
        }
    }

    [Fact]
    public void ExistingProfilesDefaultToGaugesAndRetainTheirSelectedView()
    {
        var file = Path.GetTempFileName();
        try
        {
            using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={file}"))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA user_version = 2";
                command.ExecuteNonQuery();
            }

            var database = new LocalDatabase(file);
            Assert.Equal(MonitorView.Gauges, database.ReadView());
            database.SaveView(MonitorView.Charts);
            var reopened = new LocalDatabase(file);
            Assert.Equal(MonitorView.Charts, reopened.ReadView());
            Assert.Throws<ArgumentOutOfRangeException>(() => reopened.SaveView((MonitorView)42));
            reopened.SaveView(MonitorView.Gauges);
            Assert.Equal(MonitorView.Gauges, database.ReadView());
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(file);
        }
    }

    [Fact]
    public async Task WindowsSamplerReturnsPhysicalMemoryAndCounterDeltas()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var sampler = new WindowsSampler();
        sampler.Read();
        await Task.Delay(1100, TestContext.Current.CancellationToken);
        var sample = sampler.Read();
        Assert.InRange(sample.Memory, 0, 100);
        Assert.True(sample.TotalGiB > 0);
        Assert.InRange(sample.Cpu ?? -1, 0, 100);
        if (sample.Gpu is double gpu) Assert.InRange(gpu, 0, 100);
        if (sample.Disk is double disk) Assert.InRange(disk, 0, 100);
    }
}
