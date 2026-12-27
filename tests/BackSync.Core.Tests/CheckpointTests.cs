using System.Security.Cryptography;

namespace BackSync.Core.Tests;

/// <summary>Checkpoints with the real scanner, file mover and lists, on temporary folders (R-CHK-001).</summary>
public sealed class CheckpointTests : IDisposable
{
    private static readonly DateTime Written = new(2020, 2, 29, 8, 30, 0, DateTimeKind.Utc);

    private readonly string _root = Directory.CreateTempSubdirectory("backsync-test-").FullName;
    private readonly FakeTime _time = new(new DateTimeOffset(2026, 12, 1, 20, 15, 30, TimeSpan.Zero));
    private readonly Guid _task = Guid.NewGuid();
    private readonly CheckpointStore _checkpoints = new();
    private readonly string _original;
    private readonly string _place;
    private DriveRoom? _room;

    public CheckpointTests()
    {
        _original = Path.Combine(_root, "original");
        _place = Path.Combine(_root, "place");
        Directory.CreateDirectory(_original);
        Directory.CreateDirectory(_place);
    }

    private string Folder => Path.Combine(_place, "BackSync Checkpoints", "Photos");

    public void Dispose()
    {
        foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(_root, true);
    }

    /// <summary>TC-1 (C1, C2, C4, C5).</summary>
    [Fact]
    public void EachCheckpointHoldsACopyOfEveryFile()
    {
        WriteHundred();
        Assert.Equal((RunOutcome.Complete, 100), Outcome(Save()));
        var first = Assert.Single(List());
        var before = Fingerprints(first);
        for (var i = 0; i < 3; i++)
        {
            Write($"folder {i}/{i}.txt", "changed");
        }

        _time.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal((RunOutcome.Complete, 100), Outcome(Save()));

        Assert.Equal(["2026-12-01 2015", "2026-12-01 2016"], Directory.GetDirectories(Folder).Select(Path.GetFileName).Order());
        var both = List();
        Assert.Equal(["BackSync Checkpoints/Photos/2026-12-01 2016", "BackSync Checkpoints/Photos/2026-12-01 2015"], both.Select(c => c.Folder));
        Assert.All(both, c =>
        {
            var files = Directory.GetFiles(FullOf(c), "*", SearchOption.AllDirectories);
            Assert.Equal((100, 100, 0), (files.Length, c.FileCount, c.SkippedCount));
            Assert.All(files, f => Assert.True(File.GetAttributes(f).HasFlag(FileAttributes.ReadOnly)));
            Assert.Equal(files.Sum(f => new FileInfo(f).Length), c.TotalSize);
            Assert.Equal(Fingerprints(c), _checkpoints.Read(_place, c)!.Files.ToDictionary(f => f.Path, f => f.Hash));
        });
        Assert.Equal(before, Fingerprints(first)); // V1
        Assert.Equal(3, Fingerprints(both[0]).Except(before).Count());
        Assert.Equal(Written, File.GetLastWriteTimeUtc(Path.Combine(FullOf(first), "folder 5", "5.txt")));
    }

    /// <summary>C1: folders without files are part of the folder too.</summary>
    [Fact]
    public void EmptyFoldersAndTheirTimesAreKept()
    {
        Directory.CreateDirectory(Path.Combine(_original, "empty"));
        Directory.SetLastWriteTimeUtc(Path.Combine(_original, "empty"), Written);
        Assert.Equal(RunOutcome.Complete, Save().Outcome);
        Assert.Equal(Written, Directory.GetLastWriteTimeUtc(Path.Combine(FullOf(Assert.Single(List())), "empty")));
    }

    /// <summary>TC-3 (C6): the drive is removed after 40 of 100 files.</summary>
    [Fact]
    public void OneThatWasCutOffIsNeverShownAndIsGoneWhenTheDriveIsBack()
    {
        WriteHundred();
        Save();
        var finished = Assert.Single(List());
        var before = Fingerprints(finished);
        _time.Advance(TimeSpan.FromMinutes(1));

        var away = _place + " away";
        var result = Save(new FileMover(new FilesUntil(41, () => Directory.Move(_place, away))));
        Assert.Equal((RunOutcome.Stopped, 40), Outcome(result));
        Assert.False(Directory.Exists(_place)); // and nothing makes it again
        Directory.Move(away, _place);

        Assert.Equal(2, Directory.GetDirectories(Folder).Length);
        Assert.Equal([finished], List());
        _checkpoints.RemoveUnfinished(_place, Guid.NewGuid(), default);
        Assert.Equal(2, Directory.GetDirectories(Folder).Length); // that of another task is not touched

        _checkpoints.RemoveUnfinished(_place, _task, default);

        Assert.Equal([FullOf(finished), FullOf(finished) + ".jsonl"], Directory.GetFileSystemEntries(Folder).Order(StringComparer.Ordinal));
        Assert.Equal(before, Fingerprints(finished));
    }

    /// <summary>C6: the next run deletes what is left before it starts, even with the same date.</summary>
    [Fact]
    public void StoppingLeavesNothingBehindAfterTheNextRun()
    {
        WriteHundred();
        using var stop = new CancellationTokenSource();
        var result = Save(progress: new Told(p =>
        {
            if (p.Done == 10)
            {
                stop.Cancel();
            }
        }), cancellationToken: stop.Token);
        Assert.Equal(RunOutcome.Stopped, result.Outcome);
        Assert.Empty(List());

        Assert.Equal(RunOutcome.Complete, Save().Outcome);
        Assert.Equal(100, Assert.Single(List()).FileCount);
        Assert.Single(Directory.GetDirectories(Folder));
    }

    /// <summary>R-PLC-004.C1: when Windows lets the drive go, the current file is finished and no other begun.</summary>
    [Fact]
    public void ReleasingTheDriveLeavesItUnfinished()
    {
        WriteHundred();
        using var release = new CancellationTokenSource();
        var result = Save(progress: new Told(p =>
        {
            if (p is { Done: 10, File: not null })
            {
                release.Cancel();
            }
        }), noNewFile: release.Token);
        Assert.Equal((RunOutcome.Stopped, 11), Outcome(result));
        Assert.Empty(List());
    }

    /// <summary>TC-3 (C7): a file in use does not hold up the checkpoint, which says that it lacks it.</summary>
    [Fact]
    public void AFileInUseIsNamedAsSkipped()
    {
        WriteHundred();
        var result = Save(new InUse("folder 7/7.txt"));
        Assert.Equal((RunOutcome.CompleteWithSkips, 99), Outcome(result));
        Assert.Equal([new SkippedPath("folder 7/7.txt", SkipReason.InUse)], result.Skipped);
        var saved = Assert.Single(List());
        Assert.Equal((99, 1), (saved.FileCount, saved.SkippedCount));
        Assert.Equal(result.Skipped, _checkpoints.Read(_place, saved)!.Skipped);
    }

    /// <summary>C7: a file that changes while it is copied is not kept half old and half new.</summary>
    [Fact]
    public void AFileThatChangesWhileItIsCopiedIsSkipped()
    {
        Write("a.txt", "a");
        Write("b.txt", "b");
        var result = Save(new AfterCopy("a.txt", () => Write("a.txt", "newer")));
        Assert.Equal([new SkippedPath("a.txt", SkipReason.ChangedSince)], result.Skipped);
        Assert.Equal(["b.txt"], Fingerprints(Assert.Single(List())).Keys);
    }

    /// <summary>One that was changed before its turn is copied as it is now: there is no later run that would.</summary>
    [Fact]
    public void AFileThatChangedBeforeItsTurnIsCopiedAsItIsNow()
    {
        Write("a.txt", "a");
        Write("b.txt", "b");
        var result = Save(new AfterCopy("a.txt", () => Write("b.txt", "newer")));
        Assert.Equal((RunOutcome.Complete, 2), Outcome(result));
        Assert.Equal("newer", File.ReadAllText(Path.Combine(FullOf(Assert.Single(List())), "b.txt")));
    }

    /// <summary>TC-3 (C9): nothing is written when it does not fit.</summary>
    [Fact]
    public void WithoutEnoughRoomNothingIsWritten()
    {
        Write("a.txt", new string('a', 1000));
        _room = new DriveRoom(900, 0);
        var result = Save();
        Assert.Equal((RunOutcome.Failed, 100L), (result.Outcome, result.MissingBytes));
        Assert.Empty(Directory.GetFileSystemEntries(_place));
    }

    /// <summary>C8 and F-CHK-1.AC5: a full drive costs the new checkpoint, never an earlier one.</summary>
    [Fact]
    public void WhenTheDriveFillsUpTheNewOneIsGivenUp()
    {
        WriteHundred();
        Save();
        var finished = Assert.Single(List());
        var before = Fingerprints(finished);
        _time.Advance(TimeSpan.FromMinutes(1));

        var result = Save(new AfterCopy("folder 5/5.txt", () => _room = new DriveRoom(1, 0)));

        Assert.Equal(RunOutcome.Failed, result.Outcome);
        Assert.True(result.MissingBytes > 0);
        Assert.Equal([finished], List());
        Assert.Equal(before, Fingerprints(finished));
        Assert.Single(Directory.GetDirectories(Folder));
    }

    /// <summary>R-CPY-003.C5: what the drive cannot hold is skipped with its reason.</summary>
    [Fact]
    public void NamesThatWindowsDoesNotAllowAreSkipped()
    {
        Write("a.txt", "a");
        Write("what?.txt", "b");
        Assert.Equal([new SkippedPath("what?.txt", SkipReason.NameNotAllowed)], Save().Skipped);
        Assert.Equal(1, Assert.Single(List()).SkippedCount);
    }

    /// <summary>A checkpoint without any of its files is none.</summary>
    [Fact]
    public void WhenNoFileCanBeCopiedThereIsNoCheckpoint()
    {
        Write("a.txt", "a");
        var result = Save(new InUse("a.txt"));
        Assert.Equal((RunOutcome.Failed, 0), Outcome(result));
        Assert.Equal([new SkippedPath("a.txt", SkipReason.InUse)], result.Skipped);
        Assert.Empty(List());
        Assert.Empty(Directory.GetDirectories(Folder));
    }

    /// <summary>C8: two within the same minute do not share a folder, nor does BackSync use one that is there already.</summary>
    [Fact]
    public void AFolderThatIsThereIsNeverUsed()
    {
        Write("a.txt", "a");
        Directory.CreateDirectory(Path.Combine(Folder, "2026-12-01 2015"));
        File.WriteAllText(Path.Combine(Folder, "2026-12-01 2015", "a.txt"), "mine");
        Save();
        Save();
        Assert.Equal(["2026-12-01 2015 (3)", "2026-12-01 2015 (2)"], List().Select(c => Path.GetFileName(c.Folder)));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(Folder, "2026-12-01 2015", "a.txt")));
    }

    [Theory]
    [InlineData("Photos: 2026", "Photos- 2026")]
    [InlineData("Photos. ", "Photos")]
    [InlineData("con", "_con")]
    [InlineData("..", "_")]
    [InlineData("a/b", "a-b")]
    public void TheTaskNameBecomesAFolderName(string name, string folder)
    {
        Write("a.txt", "a");
        Save(name: name);
        Assert.Equal([folder], Directory.GetDirectories(Path.Combine(_place, "BackSync Checkpoints")).Select(Path.GetFileName));
        Assert.Equal(name, Assert.Single(List()).TaskName);
    }

    /// <summary>F-CHK-1.C4: only the user deletes one, and then as a whole.</summary>
    [Fact]
    public void DeletingTakesTheWholeCheckpointAndNoOther()
    {
        WriteHundred();
        Save();
        _time.Advance(TimeSpan.FromMinutes(1));
        Save();
        var (newer, older) = (List()[0], List()[1]);
        var before = Fingerprints(newer);

        Assert.Equal(CheckpointRemoval.Gone, _checkpoints.Delete(_place, older));

        Assert.Equal([newer], List());
        Assert.False(Path.Exists(FullOf(older)));
        Assert.False(Path.Exists(FullOf(older) + ".jsonl"));
        Assert.Equal(before, Fingerprints(newer));
    }

    [Fact]
    public void DeletingLeavesWhatBackSyncDidNotPutThere()
    {
        Write("sub/a.txt", "a");
        Save();
        var saved = Assert.Single(List());
        var mine = Path.Combine(FullOf(saved), "sub", "mine.txt");
        File.WriteAllText(mine, "mine");

        Assert.Equal(CheckpointRemoval.OthersLeft, _checkpoints.Delete(_place, saved));

        Assert.Equal([mine], Directory.GetFiles(FullOf(saved), "*", SearchOption.AllDirectories));
        Assert.Empty(List());
    }

    /// <summary>C6: one whose deletion was cut off lacks files, so it is not shown, and the rest goes later.</summary>
    [Fact]
    public void ADeletionThatIsCutOffIsFinishedLater()
    {
        WriteHundred();
        Save();
        var saved = Assert.Single(List());

        Assert.Equal(CheckpointRemoval.Unfinished, new CheckpointStore(new FailingDelete(40)).Delete(_place, saved));

        Assert.Empty(List());
        Assert.True(Directory.Exists(FullOf(saved)));
        _checkpoints.RemoveUnfinished(_place, _task, default);
        Assert.Empty(Directory.GetFileSystemEntries(Folder));
    }

    /// <summary>The list is on a drive that others can write to: a path in it that leads elsewhere is not followed.</summary>
    [Theory]
    [InlineData("../../../../precious.txt")]
    [InlineData("link/precious.txt")]
    public void AListCannotLeadOutOfItsFolder(string path)
    {
        var precious = Path.Combine(_root, "elsewhere", "precious.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(precious)!);
        File.WriteAllText(precious, "precious");
        File.WriteAllText(Path.Combine(_root, "precious.txt"), "precious");
        Write("a.txt", "a");
        Save();
        var saved = Assert.Single(List());
        Directory.CreateSymbolicLink(Path.Combine(FullOf(saved), "link"), Path.GetDirectoryName(precious)!);
        var list = FullOf(saved) + ".jsonl";
        File.WriteAllText(list, File.ReadAllText(list).Replace("a.txt", path, StringComparison.Ordinal));

        _checkpoints.Delete(_place, saved);

        Assert.True(File.Exists(precious));
        Assert.True(File.Exists(Path.Combine(_root, "precious.txt")));
    }

    /// <summary>Whatever cannot be read is neither shown nor deleted.</summary>
    [Fact]
    public void ADamagedListIsLeftAlone()
    {
        Write("a.txt", "a");
        Save();
        var saved = Assert.Single(List());
        File.WriteAllText(FullOf(saved) + ".jsonl", "{ torn");
        Assert.Empty(List());
        _checkpoints.RemoveUnfinished(_place, _task, default);
        Assert.True(File.Exists(Path.Combine(FullOf(saved), "a.txt")));
        Assert.Equal(CheckpointRemoval.Unfinished, _checkpoints.Delete(_place, saved));
        Assert.True(File.Exists(Path.Combine(FullOf(saved), "a.txt")));
    }

    /// <summary>TC-4 (C8): sixty days of other work on the same drive.</summary>
    [Fact]
    public void NothingElseChangesAFinishedCheckpoint()
    {
        WriteHundred();
        for (var i = 0; i < 3; i++)
        {
            Save();
            _time.Advance(TimeSpan.FromMinutes(1));
        }

        var before = List().Select(Fingerprints).ToList();
        var saved = List();
        Assert.Equal(3, saved.Count);
        var mover = new FileMover();
        var engine = new SyncEngine(new FolderScanner(), mover, new FakeRoom(() => _room), _time);
        var (backupStore, syncStore) = (new MemoryStore(), new MemoryStore());
        var (backup, sync) = (Guid.NewGuid(), Guid.NewGuid());
        for (var day = 0; day < 60; day++)
        {
            _time.Advance(TimeSpan.FromDays(1));
            var now = _time.GetUtcNow().UtcDateTime;
            Write($"folder {day}/{day}.txt", $"day {day}");
            File.Delete(Path.Combine(_original, $"folder {day + 30}", $"{day + 30}.txt"));
            var rule = new SetAsideRule(backup, "Backup", now, 30);
            engine.RunBackup(
                _original, _place, backupStore, backup, rule,
                day == 0 ? new FirstMatch(null, () => { }) : null, null, null, default);
            engine.RunSync(
                _original, _place, syncStore, sync, rule with { TaskId = sync },
                new SyncMatch(day > 0, "place", null, _ => { }), null, null, default);
            mover.SetAside.Expire(_place, now, _ => 30, default);
            _checkpoints.RemoveUnfinished(_place, _task, default);
        }

        Assert.True(File.Exists(Path.Combine(_place, "folder 1", "1.txt"))); // the other work was done
        Assert.Equal(saved, List());
        Assert.Equal(before, List().Select(Fingerprints));
        Assert.False(Directory.Exists(Path.Combine(_original, "BackSync Checkpoints")));
    }

    /// <summary>BackSync's own folders in the original are not part of a checkpoint.</summary>
    [Fact]
    public void MarkersAndFilesSetAsideAreNotCopied()
    {
        Write(".backsync/place.json", "{}");
        Write(".backsync/removed/x/old.txt", "old");
        Write("BackSync Checkpoints/Other/2026-01-01 0000/a.txt", "a");
        Write("a.txt", "a");
        Save();
        Assert.Equal(["a.txt"], Fingerprints(Assert.Single(List())).Keys);
    }

    /// <summary>R-CHK-002.C6: it is saved later as a whole, and never without its large files.</summary>
    [Fact]
    public void WhileTheBatteryIsLowACheckpointWithALargeFileIsNotBegun()
    {
        Write("small.txt", "a");
        Write("large.bin", "0123456789");

        var result = Save(putsOff: size => size > 5);

        Assert.Equal((RunOutcome.NotStarted, 0), Outcome(result));
        Assert.Equal(new SkippedPath("large.bin", SkipReason.SavesPower), Assert.Single(result.Skipped));
        Assert.False(Directory.Exists(Path.Combine(_place, "BackSync Checkpoints")));

        Assert.Equal((RunOutcome.Complete, 2), Outcome(Save(putsOff: size => size > 10)));
    }

    /// <summary>R-CHK-002.C6: one that has begun is finished, whatever the battery does.</summary>
    [Fact]
    public void ACheckpointThatHasBegunIsFinishedOnALowBattery()
    {
        Write("a.bin", "0123456789");
        Write("b.bin", "0123456789");
        var isLow = false;
        var progress = new Reporting(_ => isLow = true);

        Assert.Equal((RunOutcome.Complete, 2), Outcome(Save(progress: progress, putsOff: _ => isLow)));
        Assert.True(isLow);
    }

    private sealed class Reporting(Action<RunProgress> to) : IProgress<RunProgress>
    {
        public void Report(RunProgress value) => to(value);
    }

    private static (RunOutcome Outcome, int Copied) Outcome(RunResult result) => (result.Outcome, result.Copied);

    private IReadOnlyList<Checkpoint> List() => _checkpoints.List(_place, _task);

    private string FullOf(Checkpoint checkpoint) => Path.Combine(_place, checkpoint.Folder.Replace('/', Path.DirectorySeparatorChar));

    private Dictionary<string, string> Fingerprints(Checkpoint checkpoint) =>
        Directory.GetFiles(FullOf(checkpoint), "*", SearchOption.AllDirectories).ToDictionary(
            f => Path.GetRelativePath(FullOf(checkpoint), f).Replace(Path.DirectorySeparatorChar, '/'),
            f => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))));

    private RunResult Save(
        IFileMover? mover = null, IProgress<RunProgress>? progress = null, string name = "Photos",
        Func<long, bool>? putsOff = null, CancellationToken cancellationToken = default, CancellationToken noNewFile = default) =>
        new SyncEngine(new FolderScanner(), mover ?? new FileMover(), new FakeRoom(() => _room), _time)
            .RunCheckpoint(_original, _place, _checkpoints, _task, name, progress, putsOff, cancellationToken, noNewFile);

    private void WriteHundred()
    {
        for (var i = 0; i < 100; i++)
        {
            Write($"folder {i}/{i}.txt", $"contents {i}");
        }
    }

    private void Write(string path, string contents)
    {
        var full = Path.Combine(_original, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, contents);
        File.SetLastWriteTimeUtc(full, contents.StartsWith("contents", StringComparison.Ordinal) ? Written : Written.AddSeconds(contents.Length));
    }

    private sealed class Told(Action<RunProgress> tell) : IProgress<RunProgress>
    {
        public void Report(RunProgress value) => tell(value);
    }

    /// <summary>A drive that goes away when this many files are begun.</summary>
    private sealed class FilesUntil(int count, Action goAway) : DestinationFiles
    {
        private int _begun;

        public override FileStream Create(string path)
        {
            if (++_begun == count)
            {
                goAway();
                throw new IOException("The drive is gone.");
            }

            return base.Create(path);
        }
    }

    private sealed class FailingDelete(int after) : DestinationFiles
    {
        private int _deleted;

        public override void Delete(string path)
        {
            if (++_deleted > after)
            {
                throw new IOException("The drive is gone.");
            }

            base.Delete(path);
        }
    }

    private class Wrapped : IFileMover
    {
        private readonly FileMover _mover = new();

        public void CreateFolder(string root, string path) => _mover.CreateFolder(root, path);

        public virtual CopiedFile CopyFile(
            string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken,
            string? target = null, Action<long>? copied = null) =>
            _mover.CopyFile(fromRoot, toRoot, path, replace, cancellationToken, target, copied);

        public void RemoveFile(string root, string path, SetAsideRule rule) => _mover.RemoveFile(root, path, rule);

        public void RemoveFolder(string root, string path) => _mover.RemoveFolder(root, path);

        public DateTime SetModified(string root, string path, bool isFolder, DateTime modifiedUtc) =>
            _mover.SetModified(root, path, isFolder, modifiedUtc);

        public string Hash(string root, string path, CancellationToken cancellationToken) => _mover.Hash(root, path, cancellationToken);

        public void DeleteLeftover(string root, string path) => _mover.DeleteLeftover(root, path);

        public bool CanWrite(string root) => _mover.CanWrite(root);

        public void WriteMarker(string root, Guid placeId) => _mover.WriteMarker(root, placeId);

        public void WriteDriveMarker(string root, Guid driveId) => _mover.WriteDriveMarker(root, driveId);

        public void RemoveMarker(string root, Guid placeId) => _mover.RemoveMarker(root, placeId);
    }

    private sealed class InUse(string file) : Wrapped
    {
        public override CopiedFile CopyFile(
            string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken,
            string? target = null, Action<long>? copied = null) =>
            path == file
                ? throw new FileInUseException(new IOException("in use"))
                : base.CopyFile(fromRoot, toRoot, path, replace, cancellationToken, target, copied);
    }

    private sealed class AfterCopy(string file, Action then) : Wrapped
    {
        public override CopiedFile CopyFile(
            string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken,
            string? target = null, Action<long>? copied = null)
        {
            var copy = base.CopyFile(fromRoot, toRoot, path, replace, cancellationToken, target, copied);
            if (path == file)
            {
                then();
            }

            return copy;
        }
    }
}
