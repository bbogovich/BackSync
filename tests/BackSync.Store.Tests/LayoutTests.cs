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

    /// <summary>R-HLT-001.C3: links from before their creation was stored count from their first run, or from now.</summary>
    [Fact]
    public void LinksOfAnOlderVersionGetATimeOfCreation()
    {
        SqliteStore.Open(Folder, TimeProvider.System, [.. Layout.Steps.Take(2)]).Store!.Dispose();
        var (ran, never) = (Guid.NewGuid(), Guid.NewGuid());
        _ = Ask($"""
            INSERT INTO place (id, name, kind, location) VALUES ('{never}', 'p', 'Computer', 'x');
            INSERT INTO task VALUES ('{never}', 't', 'Backup', 'OnRequest', NULL, 30, '[]', 0, '{never}');
            INSERT INTO link VALUES ('{ran}', '{never}', 0, '{never}', 30, 1, NULL, NULL);
            INSERT INTO link VALUES ('{never}', '{never}', 1, '{never}', 30, 0, NULL, NULL);
            INSERT INTO run VALUES ('a', '{ran}', {Samples.Noon.AddDays(1).Ticks}, NULL, 'Stopped', 0, 0);
            INSERT INTO run VALUES ('{ran}', '{ran}', {Samples.Noon.Ticks}, NULL, 'Stopped', 0, 0);
            """);

        using var store = SqliteStore.Open(Folder, TimeProvider.System).Store!;

        var links = store.GetTasks()[0].Links;
        Assert.Equal((ran, Samples.Noon), (links[0].Id, links[0].CreatedUtc));
        Assert.InRange(links[1].CreatedUtc, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(5));
        Assert.Null(links[0].LastRemindedUtc);
    }

    /// <summary>R-PLC-002: places from before drives were known are kept as they are, on no drive.</summary>
    [Fact]
    public void PlacesOfAnOlderVersionAreOnNoDrive()
    {
        SqliteStore.Open(Folder, TimeProvider.System, [.. Layout.Steps.Take(3)]).Store!.Dispose();
        var id = Guid.NewGuid();
        _ = Ask($@"INSERT INTO place (id, name, kind, location, has_marker) VALUES ('{id}', 'p', 'Computer', 'E:\p', 1)");

        using var store = SqliteStore.Open(Folder, TimeProvider.System).Store!;

        Assert.Equal(new Place(id, "p", PlaceKind.Computer, @"E:\p"), Assert.Single(store.GetPlaces()));
        Assert.Empty(store.GetDrives());
        Assert.Empty(store.GetLeftAlone());
    }

    /// <summary>Tasks from before BackSync ran by itself go on running only when the user asks, and nothing is paused.</summary>
    [Fact]
    public void AnOlderTaskIsNotSwitchedToAutomatic()
    {
        using (var older = SqliteStore.Open(Folder, TimeProvider.System, [.. Layout.Steps.Take(7)]).Store!)
        {
            Samples.AddTask(older);
        }

        using var store = SqliteStore.Open(Folder, TimeProvider.System).Store!;

        Assert.Equal(TaskMode.OnRequest, Assert.Single(store.GetTasks()).Mode);
        Assert.Equal(new AppSettings(), store.GetSettings());
    }

    /// <summary>R-CPY-003.C4: a name that was stored in the way of a Mac is found under both forms, and only once.</summary>
    [Fact]
    public void NamesOfAnOlderVersionGetOneForm()
    {
        SqliteStore.Open(Folder, TimeProvider.System, [.. Layout.Steps.Take(4)]).Store!.Dispose();
        var link = Guid.NewGuid();
        _ = Ask($"""
            INSERT INTO place (id, name, kind, location) VALUES ('p', 'p', 'Computer', 'p');
            INSERT INTO task VALUES ('t', 't', 'Backup', 'OnRequest', NULL, 30, '[]', 0, 'p');
            INSERT INTO link (id, task_id, position, destination_id, remind_days, matched) VALUES ('{link}', 't', 0, 'p', 7, 1);
            INSERT INTO baseline VALUES ('{link}', '{"U\u0308.TXT"}', '{"u\u0308.txt"}', 0, 1, 1, 1, 1, NULL);
            INSERT INTO baseline VALUES ('{link}', '{"O\u0308.TXT"}', '{"o\u0308.txt"}', 0, 1, 1, 1, 1, NULL);
            INSERT INTO baseline VALUES ('{link}', '{"\u00D6.TXT"}', '{"\u00F6.txt"}', 0, 1, 1, 1, 1, NULL);
            """);

        using var newer = SqliteStore.Open(Folder, TimeProvider.System).Store!;

        Assert.Equal(2, newer.GetBaseline(link).Count);
        newer.RemoveFromBaseline(link, ["\u00FC.txt", "\u00F6.txt"]);
        Assert.Empty(newer.GetBaseline(link));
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
