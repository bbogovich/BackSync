using BackSync.Core;
using Microsoft.Data.Sqlite;

namespace BackSync.Store.Tests;

/// <summary>R-DAT-001.TC-3 (C8): data of an older version is carried over, that of a newer one refused.</summary>
public sealed class LayoutTests : TempFolder
{
    private static readonly IReadOnlyList<string> Newer =
        [.. Layout.Steps, "ALTER TABLE place ADD COLUMN colour TEXT NOT NULL DEFAULT 'blue';"];

    [Fact]
    public void DataOfAnOlderVersionIsCarriedOver()
    {
        SyncTask task;
        using (var store = SqliteStore.Open(Folder, TimeProvider.System).Store!)
        {
            task = Samples.AddTask(store);
            store.SaveBaseline(task.Links[0].Id, [Samples.Entry("a.txt")]);
        }

        var opening = SqliteStore.Open(Folder, TimeProvider.System, Newer);

        using var newer = opening.Store!;
        Assert.Equal(StoreState.Ready, opening.State);
        Assert.Equivalent(task, Assert.Single(newer.GetTasks()), strict: true);
        Assert.Single(newer.GetBaseline(task.Links[0].Id));
        Assert.Equal(((Layout.Steps.Count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), "blue"), (Ask("PRAGMA user_version"), Ask("SELECT colour FROM place LIMIT 1")));
    }

    [Fact]
    public void DataOfANewerVersionIsRefusedAndNotChanged()
    {
        using (var store = SqliteStore.Open(Folder, TimeProvider.System, Newer).Store!)
        {
            Samples.AddTask(store);
        }

        var before = File.ReadAllBytes(Database);

        var opening = SqliteStore.Open(Folder, TimeProvider.System);

        Assert.Equal((StoreState.TooNew, null), (opening.State, opening.Store));
        Assert.Equal(before, File.ReadAllBytes(Database));
        Assert.Equal([Database], Directory.GetFiles(Folder));
    }

    [Fact]
    public void AStepThatFailsLeavesTheOlderVersion()
    {
        using (var store = SqliteStore.Open(Folder, TimeProvider.System).Store!)
        {
            Samples.AddTask(store);
        }

        var opening = SqliteStore.Open(Folder, TimeProvider.System, [.. Newer, "ALTER TABLE nothing ADD COLUMN x TEXT;"]);

        Assert.Equal(StoreState.Unavailable, opening.State);
        using var older = SqliteStore.Open(Folder, TimeProvider.System).Store!;
        Assert.Single(older.GetTasks());
    }

    private string? Ask(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={Database};Pooling=False");
        connection.Open();
        using var command = new SqliteCommand(sql, connection);
        return Convert.ToString(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
