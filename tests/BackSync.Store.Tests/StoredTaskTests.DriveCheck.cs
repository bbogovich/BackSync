using System.Security.Cryptography;
using System.Text;
using BackSync.Core;

namespace BackSync.Store.Tests;

/// <content>Checking what is really on a drive (R-HLT-003), with real files.</content>
public sealed partial class StoredTaskTests
{
    /// <summary>TC-1, C1, C2, C3, C5, V1.</summary>
    [Fact]
    public void DamagedFilesAreFoundAndOnlyThoseOfTheBackupAreCopiedAgain()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        Put("a.txt", "alpha");
        Put("sub/b.txt", "beta");
        Put("c.txt", "gamma");
        var docs = Path.Combine(home, "Docs");
        world.Start(TaskPurpose.Backup, Original, docs).RunOne(null, CancellationToken.None);
        world.Checkpoint(Original, Path.Combine(home, "Kept"));
        Assert.Equal((CheckOutcome.Complete, 0), Check(world));
        Assert.Equal((6, 28L, 0), Last(world));

        Spoil(Path.Combine(docs, "a.txt"), "alphX");
        File.Delete(Path.Combine(docs, "sub", "b.txt"));
        var kept = Directory.EnumerateFiles(Path.Combine(home, "Kept"), "c.txt", SearchOption.AllDirectories).Single();
        File.SetAttributes(kept, FileAttributes.Normal);
        Spoil(kept, "gammX");
        Assert.Equal((CheckOutcome.Complete, 3), Check(world));

        Assert.Equal(
            ["a.txt Different", "sub/b.txt Missing", "c.txt Different, checkpoint"],
            Found(world));
        var checkpoints = Tree(Path.Combine(home, "Kept"), all: true);
        var result = world.Checker.CopyAgain(Target(world).Id, null, CancellationToken.None);

        Assert.Equal((CheckOutcome.Complete, 2), (result.Outcome, result.Copied));
        Assert.Empty(result.Left);
        Assert.Equal(["a.txt: alpha", "c.txt: gamma", "sub", "sub/b.txt: beta"], Tree(docs));
        Assert.Equal(checkpoints, Tree(Path.Combine(home, "Kept"), all: true));
        Assert.Contains(Tree(docs, all: true), e => e.EndsWith(": alphX", StringComparison.Ordinal)); // set aside
        Assert.Equal(["c.txt Different, checkpoint"], Found(world));
        Assert.Equal((CheckOutcome.Complete, 1), Check(world));
        Assert.Equal(RunOutcome.Complete, Outcome(world.Tasks()[0].RunOne(null, CancellationToken.None)).Item1);
        Assert.Contains(world.Happened.GetHistory(), e => e is { Kind: HistoryKind.Repair, Copied: 2, Outcome: RunOutcome.Complete });
    }

    /// <summary>C3: what is not as it was written for a reason is no damage.</summary>
    [Fact]
    public void WhatTheUserOrTheTaskChangesIsNoDamage()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        foreach (var name in (string[])["changed.txt", "open.txt", "old.txt", "same.txt"])
        {
            Put(name, "text of " + name);
        }

        var docs = Path.Combine(home, "Docs");
        world.Start(TaskPurpose.Backup, Original, docs).RunOne(null, CancellationToken.None);
        File.WriteAllText(Path.Combine(docs, "changed.txt"), "by the user");
        Put("old.txt", "a newer text that the task has not copied yet");
        Put("new.txt", "not copied yet");
        File.WriteAllText(Path.Combine(docs, "extra.txt"), "of the user");
        using var open = new FileStream(Path.Combine(docs, "open.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Equal((CheckOutcome.Complete, 0), Check(world));

        Assert.Equal((2, 2), (Target(world).State.Last!.Files, Target(world).State.Last!.Unjudged));
    }

    /// <summary>A drive that is pulled out in the middle leaves nothing that is said to be damaged.</summary>
    [Fact]
    public void ADriveThatIsPulledOutIsNoDamageAndTheCheckGoesOnLater()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        PutMany(10);
        world.Start(TaskPurpose.Backup, Original, Path.Combine(home, "Docs")).RunOne(null, CancellationToken.None);
        var away = home.TrimEnd(Path.DirectorySeparatorChar) + " away";
        var drive = partitions.Connected[0];

        var outcome = world.Checker.Check(Target(world).Id, p =>
        {
            if (p is { Files: 4, IsWaiting: false } && Directory.Exists(home))
            {
                Directory.Move(home, away);
                partitions.Connected.Clear();
            }
        }, CancellationToken.None);

        Assert.Equal(CheckOutcome.Away, outcome);
        Assert.Empty(Found(world));
        Assert.Equal(4, Target(world).State.Files);
        Assert.Null(Target(world).State.Last);

        Directory.Move(away, home);
        partitions.Connected.Add(drive);
        Assert.Equal((CheckOutcome.Complete, 0), Check(world));
        Assert.Equal((10, 60L, 0), Last(world));
    }

    /// <summary>TC-2, C4: stopped at 40 percent, also when BackSync was closed, with other files meanwhile.</summary>
    [Fact]
    public void AStoppedCheckGoesOnFromThereAfterARestart()
    {
        var (partitions, home) = Drives();
        var clock = new Clock();
        var docs = Path.Combine(home, "Docs");
        var started = clock.Now.UtcDateTime;
        using (var world = new World(Folder, partitions: partitions, time: clock))
        {
            PutMany(10);
            world.Start(TaskPurpose.Backup, Original, docs).RunOne(null, CancellationToken.None);
            Spoil(Path.Combine(docs, "f02.txt"), "text-X");
            Assert.Equal(CheckOutcome.Stopped, StopAt(world, 4));
            Assert.Equal((4, 10), (Target(world).State.Files, Target(world).State.TotalFiles));
        }

        clock.Now += TimeSpan.FromDays(20);
        using (var world = new World(Folder, partitions: partitions, time: clock))
        {
            Assert.Null(Target(world).State.Last); // a part is not a check
            Assert.Equal(["f02.txt Different"], Found(world));
            Put("f08a.txt", "text-8");
            File.Delete(Path.Combine(Original, "f05.txt"));
            world.Tasks()[0].RunOne(null, CancellationToken.None);
            var first = 0;

            Assert.Equal(CheckOutcome.Complete, world.Checker.Check(Target(world).Id, p => first = first == 0 && !p.IsWaiting ? p.Files : first, CancellationToken.None));

            Assert.Equal(4, first);
            var last = Target(world).State.Last!;
            Assert.Equal((started, clock.Now.UtcDateTime, 10, 1), (last.StartedUtc, last.EndedUtc, last.Files, last.Damaged));
            Assert.Null(Target(world).State.StartedUtc);
        }
    }

    /// <summary>C8: the original tells, and only when neither side has changed.</summary>
    [Fact]
    public void WithoutAStoredSha256TheOriginalTells()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        foreach (var name in (string[])["changed.txt", "fine.txt", "other.txt"])
        {
            Put(name, "text of " + name);
        }

        var docs = Path.Combine(home, "Docs");
        world.Start(TaskPurpose.Backup, Original, docs).RunOne(null, CancellationToken.None);
        var link = world.Store.GetTasks()[0].Links[0].Id;
        world.Store.SaveBaseline(link, [.. world.Store.GetBaseline(link).Select(e => e with { Hash = null })]);
        Spoil(Path.Combine(docs, "other.txt"), "text oX other.txt");
        Put("changed.txt", "newer");

        Assert.Equal((CheckOutcome.Complete, 1), Check(world));

        Assert.Equal(["other.txt DiffersFromOriginal"], Found(world));
        Assert.Equal(1, Target(world).State.Last!.Unjudged);
        Assert.Equal(
            [("changed.txt", null), ("fine.txt", HashOf("text of fine.txt")), ("other.txt", null)],
            world.Store.GetBaseline(link).OrderBy(e => e.Path, StringComparer.Ordinal).Select(e => (e.Path, e.Hash?.ToUpperInvariant())));
        var result = world.Checker.CopyAgain(Target(world).Id, null, CancellationToken.None);
        Assert.Equal((0, 0), (result.Copied, result.Left.Count));
        Assert.Equal("text oX other.txt", File.ReadAllText(Path.Combine(docs, "other.txt")));
    }

    /// <summary>C5: nothing is copied that is not what was backed up, and nothing over a file that is not the damaged one.</summary>
    [Fact]
    public void CopyingAgainRefusesWhatIsNotAsItWasBackedUp()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        foreach (var name in (string[])["changed.txt", "gone.txt", "replaced.txt", "spoiled.txt"])
        {
            Put(name, "text of " + name);
        }

        var docs = Path.Combine(home, "Docs");
        world.Start(TaskPurpose.Backup, Original, docs).RunOne(null, CancellationToken.None);
        foreach (var name in (string[])["changed.txt", "gone.txt", "replaced.txt", "spoiled.txt"])
        {
            Spoil(Path.Combine(docs, name), "teXt of " + name);
        }

        Assert.Equal((CheckOutcome.Complete, 4), Check(world));
        Put("changed.txt", "a newer text");
        File.Delete(Path.Combine(Original, "gone.txt"));
        File.WriteAllText(Path.Combine(docs, "replaced.txt"), "by the user");
        Spoil(Path.Combine(Original, "spoiled.txt"), "text oX spoiled.txt"); // its size and time say that it is unchanged
        var before = Tree(docs, all: true);

        var result = world.Checker.CopyAgain(Target(world).Id, null, CancellationToken.None);

        Assert.Equal(0, result.Copied);
        Assert.Equal(
            [RestoreReason.ChangedSince, RestoreReason.NotInCopy, RestoreReason.ChangedSince, RestoreReason.Damaged],
            result.Left.OrderBy(l => l.Path, StringComparer.Ordinal).Select(l => l.Reason));
        Assert.Equal(before, Tree(docs, all: true));
        Assert.Equal(4, Found(world).Count);
    }

    /// <summary>A two-way sync is no backup, so it is not on the list of what can be checked.</summary>
    [Fact]
    public void ATwoWaySyncIsNotChecked()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        Put("a.txt", "a");
        world.Start(TaskPurpose.Same, Original, Path.Combine(home, "Docs")).RunOne(null, CancellationToken.None);

        Assert.Empty(world.Checker.Read());
    }

    /// <summary>C3: the drive is there, and the folder of the backup is not.</summary>
    [Fact]
    public void AMissingFolderIsNamedOnce()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        PutMany(3);
        world.Start(TaskPurpose.Backup, Original, Path.Combine(home, "Docs")).RunOne(null, CancellationToken.None);
        Directory.Delete(Path.Combine(home, "Docs"), recursive: true);

        Assert.Equal((CheckOutcome.Complete, 1), Check(world));
        Assert.Equal([" FolderMissing"], Found(world));
    }

    /// <summary>TC-2, C7: a run that needs the drive goes first, and the check goes on after it.</summary>
    [Fact]
    public async Task ARunThatNeedsTheDriveGoesFirst()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        PutMany(10);
        var task = world.Start(TaskPurpose.Backup, Original, Path.Combine(home, "Docs"));
        task.RunOne(null, CancellationToken.None);
        Put("f99.txt", "text99");
        Task<RunResult>? run = null;
        List<int> waited = [];

        var outcome = world.Checker.Check(Target(world).Id, p =>
        {
            if (run is not null && p.IsWaiting)
            {
                waited.Add(p.Files);
            }

            if (p is { Files: 3, IsWaiting: false } && run is null)
            {
                run = Task.Run(() => task.RunOne(null, CancellationToken.None));
                Assert.True(SpinWait.SpinUntil(() => world.Scheduler.IsAskedToGiveWay, TimeSpan.FromSeconds(30)));
            }
        }, CancellationToken.None);

        Assert.Equal((RunOutcome.Complete, 1), Outcome(await run!));
        Assert.InRange(Assert.Single(waited), 3, 4);
        Assert.Equal(CheckOutcome.Complete, outcome);
        Assert.Equal((11, 66L, 0), Last(world));
    }

    /// <summary>C7: a large file is given up for a run after 10 seconds, but only once, or it would never be read.</summary>
    [Fact]
    public async Task ALargeFileIsGivenUpOnceForARun()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions, time: new Hasty());
        Directory.CreateDirectory(Original);
        File.WriteAllBytes(Path.Combine(Original, "large.bin"), new byte[64 << 20]);
        var task = world.Start(TaskPurpose.Backup, Original, Path.Combine(home, "Docs"));
        task.RunOne(null, CancellationToken.None);
        Put("small.txt", "small");
        Task<RunResult>? run = null;
        List<int> waited = [];

        var outcome = world.Checker.Check(Target(world).Id, p =>
        {
            if (run is not null && p.IsWaiting)
            {
                waited.Add(p.Files);
            }

            if (p is { Files: 0, Bytes: > 0, IsWaiting: false } && run is null)
            {
                run = Task.Run(() => task.RunOne(null, CancellationToken.None));
                Assert.True(SpinWait.SpinUntil(() => world.Scheduler.IsAskedToGiveWay, TimeSpan.FromSeconds(30)));
                Thread.Sleep(500);
            }
        }, CancellationToken.None);

        Assert.Equal((RunOutcome.Complete, 1), Outcome(await run!));
        Assert.Equal([0], waited);
        Assert.Equal(CheckOutcome.Complete, outcome);
        Assert.Equal((2, (64L << 20) + 5, 0), Last(world));
    }

    /// <summary>C3, C5: a file that cannot be read is not said to be different, and is copied again.</summary>
    [Fact]
    public void AFileThatCannotBeReadIsNamedAsThat()
    {
        if (OperatingSystem.IsWindows())
        {
            return; // there is no way to make one there without a bad drive
        }

        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        PutMany(2);
        var docs = Path.Combine(home, "Docs");
        world.Start(TaskPurpose.Backup, Original, docs).RunOne(null, CancellationToken.None);
        File.SetUnixFileMode(Path.Combine(docs, "f01.txt"), UnixFileMode.None);

        Assert.Equal((CheckOutcome.Complete, 1), Check(world));
        Assert.Equal(["f01.txt Unreadable"], Found(world));
        Assert.Equal(1, world.Checker.CopyAgain(Target(world).Id, null, CancellationToken.None).Copied);
        Assert.Equal((CheckOutcome.Complete, 0), Check(world));
    }

    /// <summary>C7: "Unplug" waits for one file at most, and the check knows where it was.</summary>
    [Fact]
    public async Task UnpluggingEndsTheCheckAfterTheFile()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        PutMany(10);
        world.Start(TaskPurpose.Backup, Original, Path.Combine(home, "Docs")).RunOne(null, CancellationToken.None);
        Task<UnplugResult>? unplugging = null;

        var outcome = world.Checker.Check(Target(world).Id, p =>
        {
            if (p is { Files: 3, IsWaiting: false } && unplugging is null)
            {
                unplugging = Task.Run(() => world.Work.Unplug(Target(world).Id));
                Assert.True(SpinWait.SpinUntil(() => IsRefused(world.Work, Path.Combine(home, "Docs")), TimeSpan.FromSeconds(30)));
            }
        }, CancellationToken.None);

        Assert.Equal(CheckOutcome.LetGo, outcome);
        Assert.Equal(UnplugResult.Released, await unplugging!);
        Assert.InRange(Target(world).State.Files, 3, 4);
        Assert.Empty(Found(world));
    }

    /// <summary>TC-2, C6: once after 6 months from the first use or the last check, also when the drive is away.</summary>
    [Fact]
    public void TheReminderComesOnceAfterSixMonths()
    {
        var (partitions, home) = Drives();
        var clock = new Clock();
        using var world = new World(Folder, partitions: partitions, time: clock);
        PutMany(2);
        world.Start(TaskPurpose.Backup, Original, Path.Combine(home, "Docs")).RunOne(null, CancellationToken.None);
        var drive = partitions.Connected[0];
        Assert.Empty(world.Checker.TakeReminders());

        partitions.Connected.Clear();
        clock.Now = clock.Now.AddMonths(6);
        Assert.Equal(["HOME"], world.Checker.TakeReminders().Select(t => t.Name.ToUpperInvariant()));
        clock.Now = clock.Now.AddDays(1);
        Assert.Empty(world.Checker.TakeReminders());

        partitions.Connected.Add(drive);
        Assert.Equal((CheckOutcome.Complete, 0), Check(world));
        clock.Now = clock.Now.AddMonths(6).AddDays(-1);
        Assert.Empty(world.Checker.TakeReminders());
        clock.Now = clock.Now.AddDays(1);
        Assert.Single(world.Checker.TakeReminders());
        Assert.Empty(world.Checker.TakeReminders());
    }

    /// <summary>C3: the result is in the history, and says no more than was compared.</summary>
    [Fact]
    public void ACheckIsInTheHistory()
    {
        var (partitions, home) = Drives();
        using var world = new World(Folder, partitions: partitions);
        PutMany(3);
        var docs = Path.Combine(home, "Docs");
        world.Start(TaskPurpose.Backup, Original, docs).RunOne(null, CancellationToken.None);
        Spoil(Path.Combine(docs, "f01.txt"), "text-X");
        File.WriteAllText(Path.Combine(docs, "f02.txt"), "by the user");
        Check(world);

        var entry = world.Happened.GetHistory().Single(e => e.Kind == HistoryKind.Check);

        Assert.Equal((RunOutcome.CompleteWithSkips, 2, 1, 1), (entry.Outcome, entry.Copied, entry.Asked, entry.Skipped));
    }

    /// <summary>Its timers run a hundred times as fast.</summary>
    private sealed class Hasty : TimeProvider
    {
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            new Timer(base.CreateTimer(callback, state, Short(dueTime), period));

        private static TimeSpan Short(TimeSpan time) => time > TimeSpan.Zero ? time / 100 : time;

        private sealed class Timer(ITimer timer) : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period) => timer.Change(Short(dueTime), period);

            public void Dispose() => timer.Dispose();

            public ValueTask DisposeAsync() => timer.DisposeAsync();
        }
    }

    private void PutMany(int count)
    {
        for (var i = 0; i < count; i++)
        {
            Put($"f{i:D2}.txt", $"text{i:D2}");
        }
    }

    /// <summary>Other contents of the same length and time, as a drive does it.</summary>
    private static void Spoil(string file, string text)
    {
        var time = File.GetLastWriteTimeUtc(file);
        Assert.Equal(new FileInfo(file).Length, text.Length);
        File.WriteAllText(file, text);
        File.SetLastWriteTimeUtc(file, time);
    }

    private static CheckTarget Target(World world) => Assert.Single(world.Checker.Read());

    private static (CheckOutcome, int) Check(World world) =>
        (world.Checker.Check(Target(world).Id, null, CancellationToken.None), Target(world).State.Last?.Damaged ?? -1);

    private static (int, long, int) Last(World world) =>
        Target(world).State.Last is { } last ? (last.Files, last.Bytes, last.Unjudged) : default;

    private static CheckOutcome StopAt(World world, int files)
    {
        using var stop = new CancellationTokenSource();
        return world.Checker.Check(Target(world).Id, p =>
        {
            if (p.Files == files)
            {
                stop.Cancel();
            }
        }, stop.Token);
    }

    private static List<string> Found(World world) =>
        [.. Target(world).Damaged.Select(d => $"{d.Path} {d.Reason}{(d.TakenUtc is null ? "" : ", checkpoint")}")];

    private static string HashOf(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
