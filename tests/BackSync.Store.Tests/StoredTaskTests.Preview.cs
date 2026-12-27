using BackSync.Core;
using Microsoft.Data.Sqlite;

namespace BackSync.Store.Tests;

/// <content>What a run would do (R-RUN-003), with the real store and real folders.</content>
public sealed partial class StoredTaskTests
{
    /// <summary>C1, F-RUN-2.C3: whatever it finds, the store and both folders are byte for byte as they were.</summary>
    [Theory]
    [InlineData(TaskPurpose.Backup, "known")]
    [InlineData(TaskPurpose.Backup, "first")]
    [InlineData(TaskPurpose.Backup, "large")]
    [InlineData(TaskPurpose.Same, "known")]
    [InlineData(TaskPurpose.Same, "first")]
    [InlineData(TaskPurpose.Same, "large")]
    public void APreviewWritesNothing(TaskPurpose purpose, string kind)
    {
        using var world = new World(Folder, time: new Clock());
        PutMany(kind == "large" ? 60 : 6);
        Directory.CreateDirectory(Backup);
        if (kind == "first")
        {
            PutIn(Backup, "f01.txt", "other1");
            PutIn(Backup, "extra.txt", "extra");
        }

        var task = world.Start(purpose, Original, Backup);
        if (kind != "first")
        {
            task.RunOne(null, CancellationToken.None);
            for (var n = 1; n < (kind == "large" ? 60 : 2); n++)
            {
                File.Delete(Path.Combine(Original, $"f{n:00}.txt"));
            }

            Put("f00.txt", "changed");
            Put("new/deep.txt", "new");
        }

        Put("Thumbs.db", "left out");
        PutIn(Backup, "half.txt.backsync-part", "of a run that was cut off");
        var (files, store) = (Everything(), StoreAsItIs());

        var result = Assert.Single(task.Preview(null, null, CancellationToken.None)).Result!;

        Assert.Equal(files, Everything());
        Assert.Equal(store, StoreAsItIs());
        Assert.Equal(kind == "known" ? PreviewState.Known : PreviewState.Asks, result.State);
        Assert.Equal(kind == "large", result.Large.Count > 0);
        Assert.Equal(kind == "first", result.First is not null || result.Match is not null);
        if (kind == "known")
        {
            Assert.Equal(
                ["Copy new/deep.txt", "CreateFolder new", "RemoveFile f01.txt", "Replace f00.txt"],
                result.Steps.Select(s => $"{s.Act} {s.Path}").Order(StringComparer.Ordinal));
        }

        // It was no answer either, and a run still does what it would have done.
        var outcome = task.RunOne(null, CancellationToken.None).Outcome;
        Assert.Equal(kind == "known" ? RunOutcome.Complete : RunOutcome.Held, outcome);
        Assert.NotEqual(store, StoreAsItIs());
    }

    /// <summary>Each destination is looked at for itself; one that is away is named, and the others are known.</summary>
    [Fact]
    public void EachDriveHasItsOwnPreview()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var task = Create(store, Original, first, partitions: partitions);
        Put("a.txt", "a");
        task.RunOne(null, CancellationToken.None);
        Assert.Null(task.AddDestination(second));
        Put("b.txt", "b");

        Assert.Equal(["Known: b.txt", "Known: a.txt b.txt"], Told());

        partitions.Connected.RemoveAt(1);
        Directory.Move(second, second + " away");
        Assert.Equal(["Known: b.txt", "Away: "], Told());
        Assert.Single(task.Preview(null, null, CancellationToken.None)[1].Away);

        IEnumerable<string> Told() => task.Preview(null, null, CancellationToken.None)
            .Select(p => $"{p.Result!.State}: {string.Join(' ', p.Result.Steps.Select(s => s.Path).Order(StringComparer.Ordinal))}");
    }

    [Fact]
    public void CheckpointsHaveNoPreview()
    {
        using var store = Open();
        Assert.Empty(Create(store, Original, Backup, purpose: TaskPurpose.Checkpoint).Preview(null, null, CancellationToken.None));
    }

    /// <summary>It never holds up a run, and shows what is there after it.</summary>
    [Fact]
    public async Task ARunGoesFirstAndTheLookBeginsAgain()
    {
        using var world = new World(Folder);
        var (task, other) = NeverMatched(world);
        Task<RunResult>? run = null;
        List<bool> waited = [];

        var result = task.Preview(
            new Told(() =>
            {
                if (run is null)
                {
                    run = Task.Run(() => other.RunOne(null, CancellationToken.None));
                    Assert.True(SpinWait.SpinUntil(() => world.Scheduler.IsAskedToGiveWay, TimeSpan.FromSeconds(30)));
                }
            }),
            waited.Add, CancellationToken.None);

        Assert.Equal(RunOutcome.Complete, (await run!).Outcome);
        Assert.Equal([true, false, true, false], waited);
        Assert.Contains(Assert.Single(result).Result!.Steps, s => s.Path == "Third/z.txt"); // the other run brought it
    }

    /// <summary>The user can stop it, and a drive that is let go ends it as if the drive were away.</summary>
    [Fact]
    public async Task AStopOrADriveThatIsLetGoEndsIt()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        var docs = Path.Combine(home, "Docs");
        var (task, _) = NeverMatched(world, docs);
        using var stop = new CancellationTokenSource();

        Assert.Equal(PreviewState.Stopped, Assert.Single(task.Preview(new Told(stop.Cancel), null, stop.Token)).Result!.State);
        Assert.Equal(PreviewState.Stopped, Assert.Single(task.Preview(null, null, stop.Token)).Result!.State);

        Task<UnplugResult>? unplugging = null;
        var result = Assert.Single(task.Preview(
            new Told(() =>
            {
                unplugging ??= Task.Run(() => world.Work.Unplug(world.Store.GetDrives()[0].Id));
                Assert.True(SpinWait.SpinUntil(() => IsRefused(world.Work, docs), TimeSpan.FromSeconds(30)));
            }),
            null, CancellationToken.None));

        Assert.Equal(PreviewState.Away, result.Result!.State);
        Assert.Equal([@"HOME\Docs"], result.Away.Select(a => a.Folder));
        Assert.Equal(UnplugResult.Released, await unplugging!);
    }

    /// <summary>A backup whose files have to be read to be compared, and another that writes into its original.</summary>
    private (StoredTask Task, StoredTask Other) NeverMatched(World world, string? backup = null)
    {
        backup ??= Backup;
        PutMany(5);
        PutIn(Path.Combine(Folder, "Third"), "z.txt", "z");
        for (var n = 0; n < 5; n++)
        {
            PutIn(backup, $"f{n:00}.txt", $"text{n:00}");
            File.SetLastWriteTimeUtc(Path.Combine(backup, $"f{n:00}.txt"), new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        }

        var task = world.Start(TaskPurpose.Backup, Original, backup);
        return (task, world.Start(TaskPurpose.Backup, Path.Combine(Folder, "Third"), Path.Combine(Original, "Third"), name: "Third"));
    }

    /// <summary>All that is stored, table by table. The clock of the test stands still: when a place was seen last is no part of this.</summary>
    private List<string> StoreAsItIs()
    {
        using var connection = new SqliteConnection($"Data Source={Path.Combine(Folder, "data", "backsync.db")};Pooling=False");
        connection.Open();
        List<string> all = [];
        foreach (var table in Rows("SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name"))
        {
            all.AddRange(Rows($"SELECT * FROM \"{table}\"").Select(r => $"{table}: {r}"));
        }

        return all;

        List<string> Rows(string sql)
        {
            using var command = new SqliteCommand(sql, connection);
            using var reader = command.ExecuteReader();
            List<string> rows = [];
            while (reader.Read())
            {
                rows.Add(string.Join('|', Enumerable.Range(0, reader.FieldCount)
                    .Select(i => reader.GetValue(i) is byte[] b ? Convert.ToHexString(b) : $"{reader.GetValue(i)}")));
            }

            return rows;
        }
    }

    private sealed class Told(Action told) : IProgress<RunProgress>
    {
        public void Report(RunProgress value) => told();
    }
}
