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
}
