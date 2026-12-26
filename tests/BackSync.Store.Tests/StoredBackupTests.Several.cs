using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>R-BAK-002: one original and several drives, with the real store and engine; folders stand for the drives.</summary>
public sealed partial class StoredBackupTests
{
    private const string A = "a.txt";

    /// <summary>TC-1 (C1, C2, C3, V1): each drive gets all it missed, whatever the other one received meanwhile.</summary>
    [Fact]
    public void AlternatingDrivesEachEqualTheOriginal()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var time = new Clock();
        var backup = Create(store, Original, first, time, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        var both = partitions.Connected.ToList();

        for (var day = 0; day < 8; day++)
        {
            time.Now += TimeSpan.FromDays(1);
            Write($"added {day}.txt", "new");
            Write("changed.txt", new string('x', day + 1));
            Write($"folder {day}/inside.txt", "deep");
            if (day > 0)
            {
                File.Delete(Path.Combine(Original, $"added {day - 1}.txt"));
                Directory.Delete(Path.Combine(Original, $"folder {day - 1}"), true);
            }

            // The first in the list is away as often as the second.
            var (here, away) = (day % 2, 1 - (day % 2));
            partitions.Connected.Clear();
            partitions.Connected.Add(both[here]);
            var runs = backup.Run(null, CancellationToken.None);

            Assert.Equal(RunOutcome.Complete, runs[here].Result!.Outcome);
            Assert.Equal((RunOutcome.NotStarted, runs[away].Folder), (runs[away].Result!.Outcome, Assert.Single(runs[away].Result!.Away).Folder));
            Assert.Equal(Contents(Original), Contents(here == 0 ? first : second));
            var facts = backup.Facts(look: false);
            Assert.Equal(time.Now.UtcDateTime, facts[here].Facts.LastSuccessUtc);
            Assert.Equal(day == 0 ? null : time.Now.UtcDateTime.AddDays(-1), facts[away].Facts.LastSuccessUtc);
            Assert.Equal(day == 0 ? LinkStatus.NoBackupYet : LinkStatus.Away, LinkHealth.StatusOf(facts[away].Facts, time.Now.UtcDateTime));
        }
    }

    /// <summary>TC-2 (C4): the first drive keeps its state, and plans nothing after the second was added.</summary>
    [Fact]
    public void AddingADriveLeavesTheFirstAsItIs()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var backup = Create(store, Original, first, partitions: partitions);
        Write(A, "a");
        Assert.Equal((RunOutcome.Complete, 1), Outcome(backup.RunOne(null, CancellationToken.None)));
        var link = store.GetTasks()[0].Links[0];
        var baseline = store.GetBaseline(link.Id);

        Assert.Null(backup.AddDestination(second));

        Assert.Equal(link, store.GetTasks()[0].Links[0]);
        Assert.Equal(baseline, store.GetBaseline(link.Id));
        Assert.Equal(RunOutcome.Complete, store.GetLastRun(link.Id)!.Outcome);
        var runs = backup.Run(null, CancellationToken.None);
        Assert.Equal([(RunOutcome.Complete, 0), (RunOutcome.Complete, 1)], runs.Select(r => Outcome(r.Result!)));
        Assert.Equal((0, 0), (runs[0].Result!.Replaced, runs[0].Result!.Removed));
        Assert.Equal(Contents(Original), Contents(second));
    }

    /// <summary>TC-2 (C5).</summary>
    [Theory]
    [InlineData(false, 7)]
    [InlineData(true, 45)]
    public void TheReminderDependsOnWhereTheDriveIsKept(bool offSite, int days)
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var backup = Create(store, Original, first, partitions: partitions);
        var drives = new DriveRegistry(store, partitions, new PlaceFolders(), new FileMover(), TimeProvider.System);
        var drive = drives.SetUp(partitions.Connected[1], "Office")!;
        store.SaveDrive(drive with { OffSite = offSite });

        Assert.Null(backup.AddDestination(second));

        Assert.Equal([7, days], store.GetTasks()[0].Links.Select(l => l.RemindDays));
        Assert.Equal([7, days], backup.Facts(look: false).Select(f => f.Facts.RemindDays));
    }

    /// <summary>TC-3 (C2): an error or too little room on one drive does not keep the other from its run.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADriveThatFailsDoesNotHoldUpTheOther(bool throws)
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var room = new Room(folder => !folder.StartsWith(first, StringComparison.Ordinal) ? null
            : throws ? throw new InvalidOperationException() : new DriveRoom(0, 1000));
        var backup = Create(store, Original, first, room: room, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        Write(A, "a");
        List<Guid> ended = [];

        var runs = backup.Run(null, CancellationToken.None, r => ended.Add(r.LinkId));

        Assert.Equal(throws, runs[0].Error is InvalidOperationException);
        Assert.Equal(throws ? null : RunOutcome.Failed, runs[0].Result?.Outcome);
        Assert.Equal((RunOutcome.Complete, 1), Outcome(runs[1].Result!));
        Assert.Equal(store.GetTasks()[0].Links.Select(l => l.Id), ended);
        Assert.Equal(
            [LinkStatus.Problem, LinkStatus.UpToDate],
            backup.Facts(look: false).Select(f => LinkHealth.StatusOf(f.Facts, DateTime.UtcNow)));
    }

    /// <summary>TC-3 (C2) with R-PLC-004: unplugging one drive ends its run only.</summary>
    [Fact]
    public async Task UnpluggingOneDriveLeavesTheOtherItsRun()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var (backup, work, _) = CreateWithWork(store, Original, first, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        Write(A, "a");
        Write("b.txt", "b");
        Task<UnplugResult>? unplugging = null;

        var runs = backup.Run(
            new Watch(() =>
            {
                if (unplugging is null)
                {
                    unplugging = Task.Run(() => work.Unplug(store.GetDrives().Single(d => d.Name == "HOME").Id));
                    Assert.True(SpinWait.SpinUntil(() => work.Refuses(first), TimeSpan.FromSeconds(30)));
                }
            }),
            CancellationToken.None);

        Assert.Equal(UnplugResult.Released, await unplugging!);
        Assert.Equal([RunOutcome.Stopped, RunOutcome.Complete], runs.Select(r => r.Result!.Outcome));
        Assert.Equal(Contents(Original), Contents(second));
    }

    /// <summary>TC-3 (C6), R-RUN-001.C3: what the user stops is stopped for all drives.</summary>
    [Fact]
    public void StoppingStartsNoOtherDrive()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var backup = Create(store, Original, first, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        Write(A, "a");
        using var stop = new CancellationTokenSource();

        var run = Assert.Single(backup.Run(new Watch(stop.Cancel), stop.Token));

        Assert.Equal(RunOutcome.Stopped, run.Result!.Outcome);
        Assert.Empty(Contents(second));
    }

    /// <summary>TC-3 (C7), R-BAK-001.C9 for each drive: the answer for one is none for the other, though the same files are in both.</summary>
    [Fact]
    public void EachDriveAsksForItself()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var backup = Create(store, Original, first, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        Write(A, "a");
        File.WriteAllText(Path.Combine(first, "extra.txt"), "extra");
        File.Copy(Path.Combine(first, "extra.txt"), Path.Combine(second, "extra.txt"));

        var held = backup.Run(null, CancellationToken.None);
        Assert.All(held, r => Assert.Equal(RunOutcome.Held, r.Result!.Outcome));
        backup.Agree(held[1].LinkId, held[1].Result!.Held!);
        var runs = backup.Run(null, CancellationToken.None);

        Assert.Equal([RunOutcome.Held, RunOutcome.Complete], runs.Select(r => r.Result!.Outcome));
        Assert.Equal([false, true], store.GetTasks()[0].Links.Select(l => l.Matched));
        Assert.True(File.Exists(Path.Combine(first, "extra.txt")));
        Assert.Equal(Contents(Original), Contents(second));
    }

    /// <summary>C4: a drive that is added while another is matched for the first time is not lost.</summary>
    [Fact]
    public void ADriveAddedDuringARunIsKept()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var isAdded = false;
        StoredBackup? backup = null;
        var room = new Room(_ =>
        {
            if (!isAdded)
            {
                isAdded = true;
                Assert.Null(backup!.AddDestination(second));
            }

            return null;
        });
        backup = Create(store, Original, first, room: room, partitions: partitions);
        Write(A, "a");

        Assert.Equal(RunOutcome.Complete, backup.RunOne(null, CancellationToken.None).Outcome);

        Assert.True(isAdded);
        Assert.Equal([true, false], store.GetTasks()[0].Links.Select(l => l.Matched));
        Assert.Equal(2, backup.Run(null, CancellationToken.None).Count);
    }

    /// <summary>
    /// What happens today when the original is emptied but keeps its marker, until large changes are held (R-SAF-002):
    /// each drive that was matched and is present is emptied into its own set-aside files, the one that is away at its
    /// next run. One that was never matched asks.
    /// </summary>
    [Fact]
    public void AnEmptiedOriginalEmptiesEachMatchedDriveIntoItsOwnSetAsideFiles()
    {
        var (partitions, first, second) = TwoDrives();
        var third = AddDrive(partitions, "Third", "P3");
        using var store = Open();
        var mover = new FileMover();
        var backup = Create(store, Original, first, mover: mover, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        Write(A, "a");
        _ = backup.Run(null, CancellationToken.None);
        Assert.Null(backup.AddDestination(third));
        File.WriteAllText(Path.Combine(third, A), "a");
        var away = partitions.Connected[1];
        partitions.Connected.Remove(away);

        File.Delete(Path.Combine(Original, A));
        var runs = backup.Run(null, CancellationToken.None);

        Assert.Equal([RunOutcome.Complete, RunOutcome.NotStarted, RunOutcome.Held], runs.Select(r => r.Result!.Outcome));
        Assert.Empty(Contents(first));
        Assert.Equal(A, Assert.Single(mover.SetAside.List(first)).Path);
        Assert.Single(Contents(second));
        Assert.Single(Contents(third));

        partitions.Connected.Add(away);
        _ = backup.Run(null, CancellationToken.None);
        Assert.Empty(Contents(second));
        Assert.Equal(A, Assert.Single(mover.SetAside.List(second)).Path);
        Assert.Single(Contents(third));
    }

    /// <summary>R-CPY-002.C3 for each drive: one that was away has its old files deleted when it is back.</summary>
    [Fact]
    public void OldFilesAreDeletedOnEachDrive()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var (time, mover) = (new Clock(), new FileMover());
        var backup = Create(store, Original, first, time, mover, partitions: partitions);
        Assert.Null(backup.AddDestination(second));
        foreach (var contents in (string[])["1", "22"])
        {
            Write(A, contents);
            _ = backup.Run(null, CancellationToken.None);
        }

        var away = partitions.Connected[1];
        partitions.Connected.Remove(away);
        time.Now += TimeSpan.FromDays(31);
        backup.DeleteExpired();
        Assert.Equal((0, 1), (mover.SetAside.List(first).Count, mover.SetAside.List(second).Count));

        partitions.Connected.Add(away);
        backup.DeleteExpired();
        Assert.Empty(mover.SetAside.List(second));
    }

    /// <summary>TC-3 (C8).</summary>
    [Fact]
    public void AFolderIsADestinationOnlyOnceAndNeverTheOriginal()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var backup = Create(store, Original, first, partitions: partitions);
        Assert.Null(backup.AddDestination(second));

        Assert.Equal(PlaceRefusal.AlreadyUsed, backup.AddDestination(second)?.Reason);
        Assert.Equal(PlaceRefusal.AlreadyUsed, backup.AddDestination(first)?.Reason);
        Assert.Equal(PlaceRefusal.AlreadyUsed, backup.AddDestination(Original)?.Reason);
        Assert.Equal(PlaceRefusal.CannotOpen, backup.AddDestination(Path.Combine(Folder, "missing"))?.Reason);
        Assert.Equal(2, store.GetTasks()[0].Links.Count);
    }

    /// <summary>R-SAF-003.TC-5 (C1, C2, C5, C8): no marker is left in a folder that is refused, and the drive is not set up.</summary>
    [Fact]
    public void ADestinationThatCannotWorkIsRefusedAndLeftAsItWas()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var backup = Create(store, Original, first, partitions: partitions);
        var (inOriginal, inFirst, root) = (Path.Combine(Original, "In"), Path.Combine(first, "In"), Path.GetDirectoryName(second)!);
        Directory.CreateDirectory(inOriginal);
        Directory.CreateDirectory(inFirst);
        var (task, drives) = (store.GetTasks()[0], store.GetDrives());

        Assert.Equal(new FolderRefusal(PlaceRefusal.Overlaps), backup.AddDestination(inOriginal));
        Assert.Equal(new FolderRefusal(PlaceRefusal.Overlaps), backup.AddDestination(inFirst));
        Assert.Equal(new FolderRefusal(PlaceRefusal.Overlaps), backup.AddDestination(Path.GetDirectoryName(Original)!));
        Assert.Equal(
            new FolderRefusal(PlaceRefusal.WholeDrive, Suggestion: Path.Combine(root, "First backup")), backup.AddDestination(root));

        Assert.Equal(task.Links, store.GetTasks()[0].Links);
        Assert.Equal(drives, store.GetDrives());
        Assert.All([inOriginal, inFirst, root], f => Assert.Empty(Directory.GetFiles(f, "*.json", SearchOption.AllDirectories)));
        Assert.Null(backup.AddDestination(second));
    }

    /// <summary>R-CPY-003.TC-2 (C2, C3): the largest file decides; nothing is written to a drive that cannot hold it.</summary>
    [Theory]
    [InlineData("FAT32", false)]
    [InlineData("exFAT", true)]
    [InlineData("NTFS", true)]
    [InlineData(null, true)]
    public void ADriveThatCannotHoldTheLargestFileIsNoDestination(string? format, bool fits)
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var room = new Room(() => null) { Format = folder => folder == second ? format : "NTFS" };
        var backup = Create(store, Original, first, room: room, partitions: partitions, scanner: new Enlarged("film.mp4", 5L << 30));
        Write("film.mp4", "a long one");
        Write("letter.txt", "short");

        Assert.Equal(fits ? null : "film.mp4", backup.TooLargeFor(second)?.Path);
        Assert.Equal(fits ? null : PlaceRefusal.FileTooLarge, backup.AddDestination(second)?.Reason);
        Assert.Equal(fits ? 2 : 1, store.GetTasks()[0].Links.Count);
        Assert.Equal(fits, Directory.Exists(Path.Combine(second, ".backsync")));
    }

    /// <summary>The real folders, in which one file is said to be large.</summary>
    private sealed class Enlarged(string path, long size) : IScanner
    {
        private readonly FolderScanner _scanner = new();

        public ScanResult Scan(string root, CancellationToken cancellationToken)
        {
            var found = _scanner.Scan(root, cancellationToken);
            return found with { Entries = [.. found.Entries.Select(e => e.Path == path ? e with { Size = size } : e)] };
        }

        public FileEntry? Find(string root, string path) => _scanner.Find(root, path);

        public bool IsPresent(string root) => _scanner.IsPresent(root);
    }

    /// <summary>C1: the user is told about each drive for itself.</summary>
    [Fact]
    public void TheReminderOfOneDriveIsNotThatOfTheOther()
    {
        var (partitions, first, second) = TwoDrives();
        using var store = Open();
        var time = new Clock();
        var backup = Create(store, Original, first, time, partitions: partitions);
        Assert.Null(backup.AddDestination(second));

        backup.Reminded(store.GetTasks()[0].Links[1].Id);

        Assert.Equal([null, time.Now.UtcDateTime], backup.Facts(look: false).Select(f => f.Facts.LastRemindedUtc));
        Assert.Equal([null, time.Now.UtcDateTime], store.GetTasks()[0].Links.Select(l => l.LastRemindedUtc));
    }

    /// <summary>The folder "Docs" on two drives, both connected.</summary>
    private (Partitions Partitions, string First, string Second) TwoDrives()
    {
        var (partitions, home) = Drives();
        var first = Path.Combine(home, "Docs");
        Directory.CreateDirectory(first);
        return (partitions, first, AddDrive(partitions, "Office", "P2"));
    }

    private string AddDrive(Partitions partitions, string name, string serial)
    {
        var root = Path.Combine(Folder, name) + Path.DirectorySeparatorChar;
        var folder = Path.Combine(root, "Docs");
        Directory.CreateDirectory(folder);
        partitions.Connected.Add(new Partition(root, name, serial, "H" + serial, null, "exFAT", 4));
        return folder;
    }

    private void Write(string path, string contents)
    {
        var full = Path.Combine(Original, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, contents);
    }

    /// <summary>Every folder and file with its contents, except BackSync's own.</summary>
    private static List<string> Contents(string folder) =>
        [.. Directory.GetFileSystemEntries(folder, "*", SearchOption.AllDirectories)
            .Select(p => (Path: Path.GetRelativePath(folder, p), Text: File.Exists(p) ? File.ReadAllText(p) : "folder"))
            .Where(e => !e.Path.StartsWith(".backsync", StringComparison.Ordinal))
            .Select(e => $"{e.Path}: {e.Text}")
            .Order(StringComparer.Ordinal)];
}
