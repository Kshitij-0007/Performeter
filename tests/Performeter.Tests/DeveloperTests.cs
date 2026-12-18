using Microsoft.Data.Sqlite;
using Performeter.Application.Developer;
using Performeter.Infrastructure.Developer;
using Performeter.Infrastructure.Storage;
using Xunit;

namespace Performeter.Tests;

public sealed class DeveloperTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("Performeter-");

    [Fact]
    public void LocationsAreUniquePerKindAndRemovalPreservesFiles()
    {
        var db = new LocalDatabase(Path.Combine(directory.FullName, "local.db"));
        db.Add(LocationKind.Repository, directory.FullName);
        db.Add(LocationKind.Repository, directory.FullName);
        db.Add(LocationKind.Workspace, directory.FullName);
        Assert.Single(db.List(LocationKind.Repository));
        db.Remove(LocationKind.Repository, directory.FullName);
        Assert.Empty(db.List(LocationKind.Repository));
        Assert.Single(db.List(LocationKind.Workspace));
        Assert.True(directory.Exists);
    }

    [Fact]
    public void LogReaderHandlesPartialLinesTruncationAndReplacement()
    {
        var log = Path.Combine(directory.FullName, "test.log");
        var reader = new LogReader();
        var token = TestContext.Current.CancellationToken;
        File.WriteAllText(log, "INFO hello\nWARN high\nInvalidOperation");
        Assert.Equal("Warning", reader.Read(log, token)[1].Level);
        File.AppendAllText(log, "Exception\n");
        Assert.Equal("Error", reader.Read(log, token)[0].Level);
        File.WriteAllText(log, "OK");
        Assert.Equal("OK", Assert.Single(reader.Read(log, token)).Text);
        File.Delete(log);
        Assert.Throws<FileNotFoundException>(() => reader.Read(log, token));
    }

    [Fact]
    public async Task GitReportsBranchAndHistoryOfThisCheckout()
    {
        if (!OperatingSystem.IsWindows()) return;
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !Path.Exists(Path.Combine(root.FullName, ".git"))) root = root.Parent;
        if (root == null) return;
        var git = new GitClient();
        var result = await git.InspectAsync(root.FullName, TestContext.Current.CancellationToken);
        Assert.NotEmpty(result.Branch);
        Assert.NotEmpty(result.History);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        directory.Delete(recursive: true);
    }
}
