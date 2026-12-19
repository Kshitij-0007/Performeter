using Microsoft.Data.Sqlite;
using Performeter.Application.Developer;
using Performeter.Application.Monitoring;
using Performeter.Core.Monitoring;

namespace Performeter.Infrastructure.Storage;

public sealed partial class LocalDatabase(string path) : IHistory, IMonitorSettings, ILocations
{
    private readonly Lock migrationLock = new();
    private bool initialized;

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            DefaultTimeout = 3
        }.ToString());
        try
        {
            connection.Open();
            lock (migrationLock)
            {
                if (!initialized)
                {
                    Migrate(connection);
                    initialized = true;
                }
            }
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static void Migrate(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA user_version";
        var version = (long)command.ExecuteScalar()!;
        if (version == 0)
        {
            command.CommandText = """
                CREATE TABLE samples (
                    time INTEGER PRIMARY KEY, cpu REAL, memory REAL NOT NULL, gpu REAL,
                    disk REAL, download REAL, upload REAL, total REAL NOT NULL);
                CREATE TABLE thresholds (
                    id INTEGER PRIMARY KEY CHECK(id = 1), cpu INTEGER, memory INTEGER,
                    gpu INTEGER, disk INTEGER);
                PRAGMA user_version = 1;
                """;
            command.ExecuteNonQuery();
        }
        if (version < 2)
        {
            command.CommandText = """
                CREATE TABLE locations (
                    kind TEXT NOT NULL, path TEXT NOT NULL COLLATE NOCASE,
                    PRIMARY KEY(kind, path));
                PRAGMA user_version = 2;
                """;
            command.ExecuteNonQuery();
        }
        if (version < 3)
        {
            command.CommandText = """
                CREATE TABLE monitor_view (
                    id INTEGER PRIMARY KEY CHECK(id = 1),
                    mode TEXT NOT NULL CHECK(mode IN ('Gauges', 'Charts')));
                PRAGMA user_version = 3;
                """;
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public void Record(Sample sample, DateTimeOffset cutoff)
    {
        try
        {
            using var connection = Open();
            using var transaction = connection.BeginTransaction();
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                DELETE FROM samples WHERE time < $cutoff;
                INSERT OR REPLACE INTO samples VALUES
                    ($time, $cpu, $memory, $gpu, $disk, $down, $up, $total);
                """;
            command.Parameters.AddWithValue("$cutoff", cutoff.ToUnixTimeSeconds());
            command.Parameters.AddWithValue("$time", sample.Time.ToUnixTimeSeconds());
            command.Parameters.AddWithValue("$cpu", (object?)sample.Cpu ?? DBNull.Value);
            command.Parameters.AddWithValue("$memory", sample.Memory);
            command.Parameters.AddWithValue("$gpu", (object?)sample.Gpu ?? DBNull.Value);
            command.Parameters.AddWithValue("$disk", (object?)sample.Disk ?? DBNull.Value);
            command.Parameters.AddWithValue("$down", (object?)sample.Download ?? DBNull.Value);
            command.Parameters.AddWithValue("$up", (object?)sample.Upload ?? DBNull.Value);
            command.Parameters.AddWithValue("$total", sample.TotalGiB);
            command.ExecuteNonQuery();
            transaction.Commit();
        }
        catch (SqliteException exception)
        {
            throw new IOException("Cannot save performance history.", exception);
        }
    }

    public List<Sample> ReadSince(DateTimeOffset since)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT time,cpu,memory,gpu,disk,download,upload,total
            FROM samples WHERE time >= $since ORDER BY time
            """;
        command.Parameters.AddWithValue("$since", since.ToUnixTimeSeconds());
        using var reader = command.ExecuteReader();
        var samples = new List<Sample>();
        while (reader.Read())
        {
            samples.Add(new Sample(DateTimeOffset.FromUnixTimeSeconds(reader.GetInt64(0)),
                Value(1), reader.GetDouble(2), Value(3), Value(4), Value(5), Value(6), reader.GetDouble(7)));
        }
        return samples;

        double? Value(int column) => reader.IsDBNull(column) ? null : reader.GetDouble(column);
    }

    public MonitorView ReadView()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT mode FROM monitor_view WHERE id = 1";
        return command.ExecuteScalar() is "Charts" ? MonitorView.Charts : MonitorView.Gauges;
    }

    public void SaveView(MonitorView view)
    {
        if (!Enum.IsDefined(view)) throw new ArgumentOutOfRangeException(nameof(view));
        try
        {
            using var connection = Open();
            using var command = connection.CreateCommand();
            command.CommandText = "INSERT OR REPLACE INTO monitor_view VALUES (1, $mode)";
            command.Parameters.AddWithValue("$mode", view.ToString());
            command.ExecuteNonQuery();
        }
        catch (SqliteException error)
        {
            throw new IOException("Unable to save the monitor view.", error);
        }
    }

    public Thresholds ReadThresholds()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT cpu,memory,gpu,disk FROM thresholds WHERE id = 1";
        using var reader = command.ExecuteReader();
        return reader.Read()
            ? new Thresholds(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3))
            : new Thresholds();
    }

    public void SaveThresholds(Thresholds thresholds)
    {
        if (!thresholds.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(thresholds));
        }

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR REPLACE INTO thresholds VALUES (1,$cpu,$memory,$gpu,$disk)";
        command.Parameters.AddWithValue("$cpu", thresholds.Cpu);
        command.Parameters.AddWithValue("$memory", thresholds.Memory);
        command.Parameters.AddWithValue("$gpu", thresholds.Gpu);
        command.Parameters.AddWithValue("$disk", thresholds.Disk);
        command.ExecuteNonQuery();
    }
}
