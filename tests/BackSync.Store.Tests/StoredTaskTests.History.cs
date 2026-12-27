using System.Diagnostics;
using BackSync.Core;
using Microsoft.Data.Sqlite;

namespace BackSync.Store.Tests;

/// <summary>R-HLT-002: the history tells what was done with the real folders, no more and no less.</summary>
public sealed partial class StoredTaskTests
{
    /// <summary>TC-1 (C1, C2, C5): the story of one file, and runs that did nothing are not listed.</summary>
    [Fact]
    public void AFileThatWasCopiedAskedAboutAnsweredAndRemovedIsFoundWithAllFour()
    {
        var clock = new Clock();
        using var world = new World(Folder, time: clock);
        Write("Budget.txt", "1");
        Write("other.txt", "1");
        var task = world.Start(TaskPurpose.Same, Original, Backup);
        RunAt(clock, task);
        RunAt(clock, task); // finds nothing to do
        Write("Budget.txt", "on this side", "on the other side");
        RunAt(clock, task);
        RunAt(clock, task); // the same question again
        var waiting = new WaitingFiles(world.Store, world.Places, new FolderScanner(), clock, world.History);
        clock.Now = clock.Now.AddMinutes(1);
        Assert.True(waiting.Answer(world.Store.GetQuestions()[0].Id, FileAnswer.First));
        RunAt(clock, task);
        File.Delete(Path.Combine(Original, "Budget.txt"));
        RunAt(clock, task);

        var story = world.Happened.FindInHistory("budget", 100, CancellationToken.None);

        Assert.Equal(
            [
                (HistoryKind.Run, FileAct.Removed), (HistoryKind.Run, FileAct.Replaced), (HistoryKind.FileAnswer, FileAct.Asked),
                (HistoryKind.Run, FileAct.Asked), (HistoryKind.Run, FileAct.Copied),
            ],
            story.Select(f => (f.Entry.Kind, f.Item.Act)));
        Assert.Equal(nameof(FileAnswer.First), story[2].Entry.Answer);
        Assert.Equal(5, world.Happened.GetHistory().Count);
        Assert.Equal(("Docs", 2), world.Happened.GetHistory()[^1] is var first ? (first.Task, first.Copied) : default);
    }

    /// <summary>TC-1 (C1, C7): a run that is stopped has an entry for each file it changed and for no other.</summary>
    [Fact]
    public void ARunThatIsStoppedTellsWhatItDid()
    {
        using var world = new World(Folder);
        for (var i = 0; i < 20; i++)
        {
            Write($"{i:00}.txt", "x");
        }

        var task = world.Start(TaskPurpose.Backup, Original, Backup);
        using var stop = new CancellationTokenSource();
        var seen = 0;

        var result = task.RunOne(
            new Watch(() =>
            {
                if (++seen == 7)
                {
                    stop.Cancel();
                }
            }),
            stop.Token);

        Assert.Equal(RunOutcome.Stopped, result.Outcome);
        var entry = Assert.Single(world.Happened.GetHistory());
        Assert.Equal((RunOutcome.Stopped, result.Copied), (entry.Outcome, entry.Copied));
        Assert.NotEmpty(Contents(Backup));
        Assert.Equal(Contents(Backup).Select(c => c.Split(':')[0]), Named(world, entry, FileAct.Copied));
    }

    /// <summary>TC-1 (C7): when the run ends with an error, what it did until then is told as well.</summary>
    [Fact]
    public void ARunThatBreaksOffTellsWhatItDid()
    {
        using var world = new World(Folder);
        Write("a.txt", "a");
        Write("b.txt", "b");
        var task = world.Start(TaskPurpose.Backup, Original, Backup);

        Assert.NotNull(Assert.Single(task.Run(
            new Watch(() =>
            {
                if (Directory.Exists(Backup) && Directory.GetFiles(Backup, "*.txt").Length == 2)
                {
                    throw new InvalidOperationException("broken");
                }
            }),
            CancellationToken.None)).Error);

        var entry = Assert.Single(world.Happened.GetHistory());
        Assert.Equal((RunOutcome.Stopped, 2), (entry.Outcome, entry.Copied));
        Assert.Equal(["a.txt", "b.txt"], Named(world, entry, FileAct.Copied));
    }

    /// <summary>C1: replaced, removed and skipped files are each told with their names.</summary>
    [Fact]
    public void ReplacedRemovedAndSkippedFilesAreTold()
    {
        using var world = new World(Folder, new Refusing("denied.txt"));
        Write("a.txt", "a");
        Write("b.txt", "b");
        Write("c.txt", "c");
        var task = world.Start(TaskPurpose.Backup, Original, Backup);
        _ = task.RunOne(null, CancellationToken.None);
        Write("a.txt", "changed");
        Write("denied.txt", "x");
        File.Delete(Path.Combine(Original, "b.txt"));

        var result = task.RunOne(null, CancellationToken.None);

        Assert.Equal((1, 1, 1), (result.Replaced, result.Removed, result.Skipped.Count));
        var entry = world.Happened.GetHistory()[0];
        Assert.Equal((0, 1, 1, 1), (entry.Copied, entry.Replaced, entry.Removed, entry.Skipped));
        Assert.Equal(["a.txt"], Named(world, entry, FileAct.Replaced));
        Assert.Equal(["b.txt"], Named(world, entry, FileAct.Removed));
        Assert.Equal(["denied.txt"], Named(world, entry, FileAct.Skipped));
        Assert.Equal(result.Skipped[0].Reason.ToString(), world.Happened.GetHistoryFiles(entry.Id)[^1].Reason);
    }

    /// <summary>C1: both sides of a synchronisation, each file with the side that was changed.</summary>
    [Fact]
    public void BothSidesOfASynchronisationAreTold()
    {
        using var world = new World(Folder);
        Write("start.txt", "s");
        var task = world.Start(TaskPurpose.Same, Original, Backup);
        _ = task.RunOne(null, CancellationToken.None);
        Write("here.txt", "1");
        Write("there.txt", null, "2");

        _ = task.RunOne(null, CancellationToken.None);

        var entry = world.Happened.GetHistory()[0];
        Assert.Equal((2, 1), (entry.Copied, entry.ToFirst));
        Assert.Equal(
            [("here.txt", Side.B), ("there.txt", Side.A)],
            world.Happened.GetHistoryFiles(entry.Id).Select(f => (f.Path, f.Side!.Value)).Order());
    }

    /// <summary>C1, C2: a large change waits, is answered or put back, and each of these is told.</summary>
    [Fact]
    public void ALargeChangeAndPuttingItBackAreTold()
    {
        using var world = new World(Folder);
        for (var i = 0; i < 5; i++)
        {
            Write($"{i}.txt", "x");
        }

        var task = world.Start(TaskPurpose.Backup, Original, Backup);
        _ = task.RunOne(null, CancellationToken.None);
        Remove(Original, Enumerable.Range(0, 5).Select(i => $"{i}.txt"));
        Assert.Equal(RunOutcome.Held, task.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(RunOutcome.Held, task.RunOne(null, CancellationToken.None).Outcome); // the same: not told again
        var facts = Assert.Single(task.Facts(look: false));
        _ = task.PutBack(facts.LinkId, facts.Large!, CancellationToken.None);
        Remove(Original, Enumerable.Range(0, 5).Select(i => $"{i}.txt"));
        _ = task.RunOne(null, CancellationToken.None);
        AgreeToAll(task);
        _ = task.RunOne(null, CancellationToken.None);

        var entries = world.Happened.GetHistory().Reverse().ToArray();

        Assert.Equal(
            [HistoryKind.Run, HistoryKind.Run, HistoryKind.PutBack, HistoryKind.Run, HistoryKind.Agreed, HistoryKind.Run],
            entries.Select(e => e.Kind));
        Assert.Equal((RunOutcome.Held, 5), (entries[1].Outcome, entries[1].Asked));
        Assert.Equal(5, Named(world, entries[1], FileAct.Asked).Length);
        Assert.Equal(5, Named(world, entries[2], FileAct.Copied).Length);
        Assert.Equal((5, 5), (entries[4].Asked, entries[5].Removed));
    }

    /// <summary>C1: files that the user got back and an undo are told; a copy to look at is not.</summary>
    [Fact]
    public void FilesThatWereBroughtBackAreTold()
    {
        using var world = new World(Folder);
        Put("changed.txt", "old");
        Put("deleted.txt", "old");
        Put("same.txt", "same");
        var source = world.Checkpoint(Original, Archive);
        Put("changed.txt", "the new one");
        File.Delete(Path.Combine(Original, "deleted.txt"));

        _ = world.PutBack(source, new RestoreTarget(Path.Combine(Folder, "Look")) { IsToOpen = true });
        var done = world.PutBack(source, Original);
        _ = world.Restorer.Undo(done, CancellationToken.None);

        var entries = world.Happened.GetHistory();
        Assert.Equal([HistoryKind.Undo, HistoryKind.Restore, HistoryKind.Run], entries.Select(e => e.Kind));
        Assert.Equal([2, 2], entries.Take(2).Select(e => e.Changed));
        Assert.Equal(["deleted.txt"], Named(world, entries[1], FileAct.Copied));
        Assert.Equal(["changed.txt"], Named(world, entries[1], FileAct.Replaced));
        Assert.Equal((TaskPurpose.Checkpoint, 3), (entries[2].Purpose, entries[2].Copied));
    }

    /// <summary>C2: a drive that is away and comes back.</summary>
    [Fact]
    public void ADriveThatLeavesAndComesBackIsTold()
    {
        var clock = new Clock();
        var (partitions, root) = Drives();
        using var world = new World(Folder, partitions: partitions, time: clock);
        Write("a.txt", "a");
        _ = world.Start(TaskPurpose.Backup, Original, Path.Combine(root, "Docs"));
        var place = world.Store.GetPlaces().Single(p => p.DriveId is not null).Id;
        world.Places.Changed += id => world.History.Look(world.Store, world.Places, id);
        var usb = partitions.Connected[0];
        _ = world.Places.Look(place);

        partitions.Connected.Clear();
        _ = world.Places.Look(place);
        clock.Now = clock.Now.AddDays(6);
        partitions.Connected.Add(usb);
        _ = world.Places.Look(place);

        var entries = world.Happened.GetHistory();
        Assert.Equal([HistoryKind.DriveBack, HistoryKind.DriveLeft], entries.Select(e => e.Kind));
        Assert.All(entries, e => Assert.Equal("HOME", e.To));
        Assert.Equal(6, (entries[0].StartedUtc - entries[0].SinceUtc!.Value).Days);
    }

    /// <summary>TC-1 (C8): a history that cannot be written ends no run, and what the next run needs is stored all the same.</summary>
    [Fact]
    public void AHistoryThatCannotBeWrittenEndsNoRun()
    {
        using var world = new World(Folder);
        Write("a.txt", "a");
        Write("b.txt", "b");
        var task = world.Start(TaskPurpose.Backup, Original, Backup);
        Exec("CREATE TRIGGER no_items BEFORE INSERT ON history_item BEGIN SELECT RAISE(ABORT, 'full'); END;");
        var failures = 0;
        world.History.Failed += _ => failures++;

        Assert.Equal((RunOutcome.Complete, 2), Outcome(task.RunOne(null, CancellationToken.None)));
        Assert.Equal(["a.txt: a", "b.txt: b"], Contents(Backup));
        Assert.Equal((RunOutcome.Complete, 0), Outcome(task.RunOne(null, CancellationToken.None)));
        Assert.Equal(2, Assert.Single(world.Happened.GetHistory()).Copied);
        Assert.Equal(2, failures);

        Exec("DROP TABLE history_item; DROP TABLE history_left; DROP TABLE history;");
        Write("c.txt", "c");
        Assert.Equal((RunOutcome.Complete, 1), Outcome(task.RunOne(null, CancellationToken.None)));
        Assert.Equal(3, Contents(Backup).Count);
    }

    /// <summary>The names of an entry are those of the time when it was written.</summary>
    [Fact]
    public void AnEntryKeepsTheNameThatTheTaskHad()
    {
        using var world = new World(Folder);
        Write("a.txt", "a");
        var task = world.Start(TaskPurpose.Backup, Original, Backup);
        _ = task.RunOne(null, CancellationToken.None);
        var names = Assert.Single(world.Happened.GetHistory());

        world.Store.SaveTask(task.Task with { Name = "Another name" });
        world.Store.RemoveTask(task.Task.Id);

        Assert.Equal(names, Assert.Single(world.Happened.GetHistory()));
        Assert.Equal("Docs", names.Task);
        Assert.NotEmpty(names.To);
    }

    private static void RunAt(Clock clock, StoredTask task)
    {
        clock.Now = clock.Now.AddMinutes(5);
        _ = task.RunOne(null, CancellationToken.None);
    }

    private static string[] Named(World world, HistoryEntry entry, FileAct act) =>
        [.. world.Happened.GetHistoryFiles(entry.Id).Where(f => f.Act == act).Select(f => f.Path).Order(StringComparer.Ordinal)];

    private static void Remove(string folder, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            File.Delete(Path.Combine(folder, name));
        }
    }

    private void Exec(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={Path.Combine(Folder, "data", "backsync.db")};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        _ = command.ExecuteNonQuery();
    }

    private sealed class Refusing(string name) : DestinationFiles
    {
        public override void Move(string from, string to, bool overwrite)
        {
            if (to.EndsWith(name, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException();
            }

            base.Move(from, to, overwrite);
        }
    }
}
