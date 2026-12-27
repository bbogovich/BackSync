using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Store.Tests;

/// <summary>Checkpoint tasks with the real store and real folders (R-CHK-001).</summary>
public sealed partial class StoredTaskTests
{
    [Fact]
    public void ACheckpointIsSavedListedAndDeletedByTheUser()
    {
        using var store = Open();
        var time = new Clock();
        var task = Create(store, Original, Backup, time, purpose: TaskPurpose.Checkpoint);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");

        var result = task.RunOne(null, CancellationToken.None);
        time.Now += TimeSpan.FromMinutes(1);
        task.RunOne(null, CancellationToken.None);

        Assert.Equal((RunOutcome.Complete, 1), (result.Outcome, result.Copied));
        var saved = task.Checkpoints();
        Assert.Equal(2, saved.Count);
        Assert.All(saved, s => Assert.Equal((Backup, 1, 1L), (s.Folder, s.Checkpoint.FileCount, s.Checkpoint.TotalSize)));
        Assert.True(File.Exists(Path.Combine(saved[1].Path, "a.txt")));
        Assert.Empty(store.GetBaseline(task.Task.Links[0].Id)); // nothing of it is mistaken for a backup

        Assert.Equal(CheckpointRemoval.Gone, task.DeleteCheckpoint(saved[1], CancellationToken.None));

        Assert.Equal([saved[0]], task.Checkpoints());
        Assert.False(Directory.Exists(saved[1].Path));
    }

    /// <summary>C6: what a cut off run left is deleted when BackSync looks after the drive again, and not while it is away.</summary>
    [Fact]
    public void AnUnfinishedCheckpointIsDeletedOnceItsDriveIsThere()
    {
        using var store = Open();
        var task = Create(store, Original, Backup, purpose: TaskPurpose.Checkpoint);
        for (var i = 0; i < 9; i++)
        {
            File.WriteAllText(Path.Combine(Original, $"{i}.txt"), "a");
        }

        using var stop = new CancellationTokenSource();
        Assert.Equal(RunOutcome.Stopped, task.RunOne(new Watch(stop.Cancel), stop.Token).Outcome);
        var home = Path.Combine(Backup, "BackSync Checkpoints", "Docs");
        Assert.NotEmpty(Directory.GetFileSystemEntries(home));
        Assert.Empty(task.Checkpoints());

        Directory.Move(Backup, Backup + " away");
        task.RemoveUnfinished(CancellationToken.None);
        Assert.False(Directory.Exists(Backup));
        Directory.Move(Backup + " away", Backup);
        Assert.NotEmpty(Directory.GetFileSystemEntries(home));

        task.RemoveUnfinished(CancellationToken.None);
        Assert.Empty(Directory.GetFileSystemEntries(home));
    }

    [Fact]
    public void WhileTheDriveIsAwayNothingIsListedOrDeleted()
    {
        using var store = Open();
        var task = Create(store, Original, Backup, purpose: TaskPurpose.Checkpoint);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        task.RunOne(null, CancellationToken.None);
        var saved = Assert.Single(task.Checkpoints());

        Directory.Move(Backup, Backup + " away");
        Assert.Empty(task.Checkpoints());
        Assert.Null(task.DeleteCheckpoint(saved, CancellationToken.None));
        Assert.Equal(RunOutcome.NotStarted, task.RunOne(null, CancellationToken.None).Outcome);
        Directory.Move(Backup + " away", Backup);

        Assert.Equal([saved], task.Checkpoints());
    }

    /// <summary>DLG-SETUP-03.S1: "only when I ask" has no reminder time, so such a task is never late.</summary>
    [Fact]
    public void ACheckpointOnRequestIsNeverLate()
    {
        using var store = Open();
        var time = new Clock();
        var task = Create(store, Original, Backup, time, purpose: TaskPurpose.Checkpoint);
        Assert.Equal(TaskMode.OnRequest, task.Task.Mode);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        time.Now += TimeSpan.FromDays(400);
        Assert.Equal(LinkStatus.NoBackupYet, LinkHealth.StatusOf(task.FactsOne(look: false), time.Now.UtcDateTime));

        task.RunOne(null, CancellationToken.None);
        time.Now += TimeSpan.FromDays(400);

        var facts = task.FactsOne(look: false);
        Assert.Equal(LinkStatus.UpToDate, LinkHealth.StatusOf(facts, time.Now.UtcDateTime));
        Assert.False(LinkHealth.ShouldRemind(facts, time.Now.UtcDateTime));
    }

    /// <summary>F-CHK-1.AC5: a full drive offers no file for deletion.</summary>
    [Fact]
    public void WithoutRoomACheckpointOnlySaysWhatIsMissing()
    {
        using var store = Open();
        var task = Create(store, Original, Backup, room: new Room(() => new DriveRoom(1, 0)), purpose: TaskPurpose.Checkpoint);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "abc");
        var result = task.RunOne(null, CancellationToken.None);
        Assert.Equal((RunOutcome.Failed, 2L, 0), (result.Outcome, result.MissingBytes, result.Offer.Count));
        Assert.False(Directory.Exists(Path.Combine(Backup, "BackSync Checkpoints")));
    }

    /// <summary>Another drive of a checkpoint task gets checkpoints too, under the rules for them (R-SAF-003).</summary>
    [Fact]
    public void ACheckpointTaskCanHaveASecondDrive()
    {
        using var store = Open();
        var task = Create(store, Original, Backup, purpose: TaskPurpose.Checkpoint);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        var second = Path.Combine(Folder, "Second");
        Directory.CreateDirectory(second);
        Assert.Null(task.AddDestination(second));

        task.Run(null, CancellationToken.None);

        Assert.Equal([Backup, second], task.Checkpoints().Select(c => c.Folder).Order());
    }

    /// <summary>R-HLT-001.C3: one that lacks a file counts, and the reminder leaves a week to connect the drive.</summary>
    [Theory]
    [InlineData(RepeatEvery.Week, 14)]
    [InlineData(RepeatEvery.Month, 38)]
    [InlineData(RepeatEvery.Quarter, 99)]
    public void ARepeatedCheckpointIsLateAWeekAfterItWasDue(RepeatEvery repeat, int days)
    {
        using var store = Open();
        var time = new Clock();
        var task = Create(store, Original, Backup, time, purpose: TaskPurpose.Checkpoint);
        task.Change(t => t with { Mode = TaskMode.Automatic, Repeat = repeat });
        Assert.Equal((TaskMode.Automatic, repeat), (task.Task.Mode, task.Task.Repeat));
        Assert.Equal(days, task.FactsOne(look: false).RemindDays);

        time.Now += TimeSpan.FromDays(50);
        var run = Guid.NewGuid();
        store.StartRun(run, task.Task.Links[0].Id, time.Now.UtcDateTime);
        store.FinishRun(run, time.Now.UtcDateTime, new RunResult(RunOutcome.CompleteWithSkips, 1, 0, [new("a", SkipReason.InUse)]));

        time.Now += TimeSpan.FromDays(days);
        var facts = task.FactsOne(look: false);
        Assert.Equal(LinkStatus.UpToDateExcept, LinkHealth.StatusOf(facts, time.Now.UtcDateTime));
        time.Now += TimeSpan.FromHours(1);
        Assert.Equal(LinkStatus.Late, LinkHealth.StatusOf(facts, time.Now.UtcDateTime));
        Assert.True(LinkHealth.ShouldRemind(facts, time.Now.UtcDateTime));

        task.Change(t => t with { Mode = TaskMode.OnRequest, Repeat = null });
        Assert.Equal(LinkStatus.UpToDateExcept, LinkHealth.StatusOf(task.FactsOne(look: false), time.Now.UtcDateTime));
    }

    /// <summary>R-CHK-002.C2, C6 from end to end: a new time counts at once, and one that waits for power leaves no trace.</summary>
    [Fact]
    public void ARepeatedCheckpointIsSavedByItselfAndWaitsForPower()
    {
        using var store = Open();
        _ = Create(store, Original, Backup, purpose: TaskPurpose.Checkpoint);
        var (time, mover, power) = (new Clock(), new FileMover(), new FakePower { Now = new PowerNow(false, 10) });
        var drives = new DriveRegistry(store, new Partitions(), new PlaceFolders(), mover, time);
        var places = new PlaceRegistry(store, new PlaceFolders(), mover, new NoLetters(), drives, time);
        var work = new DriveWork(drives, new Removal(), time);
        using var scheduler = new Scheduler(store, places, work, power, time);
        var task = new StoredTask(
            store, places, work, mover.SetAside, new SyncEngine(new FolderScanner(), mover, new Room(() => null), time), time,
            scheduler, store.GetTasks()[0].Id);
        var link = task.Task.Links[0];
        using (var large = File.Create(Path.Combine(Original, "film.mov")))
        {
            large.SetLength(Scheduler.LargeCopy + 1);
        }

        places.Look(task.Task.SourceId);
        places.Look(link.DestinationId);
        List<RunResult> results = [];
        scheduler.Start(turn =>
        {
            results.Add(task.Run(null, CancellationToken.None, turn: turn).Single().Result!);
            return Task.FromResult(true);
        });
        Assert.Empty(results);

        task.Change(t => t with { Mode = TaskMode.Automatic, Repeat = RepeatEvery.Month });
        time.Now += TimeSpan.FromSeconds(3);
        scheduler.Look();
        Assert.Equal((RunOutcome.NotStarted, SkipReason.SavesPower), (Assert.Single(results).Outcome, results[0].Skipped[0].Reason));
        Assert.Null(store.GetLastRun(link.Id));
        Assert.Empty(task.Checkpoints());

        power.Now = new PowerNow(true);
        Assert.Equal((2, RunOutcome.Complete), (results.Count, results[^1].Outcome));
        Assert.Single(task.Checkpoints());
        Assert.NotNull(task.FactsOne(look: false).LastSuccessUtc);
    }
}
