using Performeter.Application.Developer;

namespace Performeter.Infrastructure.Storage;

public sealed partial class LocalDatabase
{
    public List<string> List(LocationKind kind)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT path FROM locations WHERE kind = $kind ORDER BY path";
        command.Parameters.AddWithValue("$kind", kind.ToString());
        using var reader = command.ExecuteReader();
        var paths = new List<string>();
        while (reader.Read()) paths.Add(reader.GetString(0));
        return paths;
    }

    public void Add(LocationKind kind, string location) =>
        UpdateLocation("INSERT OR IGNORE INTO locations(kind, path) VALUES ($kind, $path)", kind, location);

    public void Remove(LocationKind kind, string location) =>
        UpdateLocation("DELETE FROM locations WHERE kind = $kind AND path = $path", kind, location);

    private void UpdateLocation(string sql, LocationKind kind, string location)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$kind", kind.ToString());
        command.Parameters.AddWithValue("$path", Path.TrimEndingDirectorySeparator(Path.GetFullPath(location)));
        command.ExecuteNonQuery();
    }
}
