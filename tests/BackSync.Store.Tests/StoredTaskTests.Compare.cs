using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Store.Tests;

/// <summary>What was deleted or changed since a checkpoint, with the real store and real folders (R-RST-001).</summary>
public sealed partial class StoredTaskTests
{
    [Fact]
    public void ACheckpointIsComparedWithTheOriginalAndNothingIsWritten()
    {
        using var store = Open();
        var (task, saved) = Saved(store);
        File.Delete(Path.Combine(Original, "b.txt"));
        File.SetLastWriteTimeUtc(Path.Combine(Original, "a.txt"), new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        File.WriteAllText(Path.Combine(Original, "new.txt"), "new");
        var before = Everything();
        List<string> told = [];

        var result = task.Compare(
            saved, c => told.Add(string.Join(' ', c.Files.Select(f => f.Change))), (i, f) => told.Add($"{i} {f.Change}"), CancellationToken.None);

        Assert.Equal((ComparisonState.Complete, saved), (result.State, result.Checkpoint));
        Assert.Equal([("a.txt", FileChange.Same), ("b.txt", FileChange.Deleted)], result.Files.Select(f => (f.Then.Path, f.Change)));
        Assert.Equal(["ToBeRead Deleted", "0 Same"], told);
        Assert.Equal(before, Everything());
    }

    [Fact]
    public void WhatIsAwayIsToldApart()
    {
        using var store = Open();
        var (task, saved) = Saved(store);

        Directory.Move(Original, Original + " away");
        var result = Compare();
        Assert.Equal(ComparisonState.OriginalAway, result.State);
        Assert.Equal([FileChange.Unknown, FileChange.Unknown], result.Files.Select(f => f.Change)); // can still be opened
        Directory.Move(Original + " away", Original);

        Directory.Move(Backup, Backup + " away");
        Assert.Equal((ComparisonState.CheckpointAway, 0), (Compare().State, Compare().Files.Count));
        Directory.Move(Backup + " away", Backup);

        var list = Assert.Single(Directory.GetFiles(Path.Combine(Backup, "BackSync Checkpoints", "Docs"), "*.jsonl"));
        File.SetAttributes(list, FileAttributes.Normal);
        File.AppendAllText(list, "damaged");
        Assert.Equal(ComparisonState.ListUnreadable, Compare().State);

        CheckpointComparison Compare() => task.Compare(saved, null, null, CancellationToken.None);
    }

    /// <summary>TC-2 (C5): a program that saves what it opened does not reach the checkpoint.</summary>
    [Fact]
    public void AnOldVersionIsOpenedAsACopy()
    {
        using var store = Open();
        var (task, saved) = Saved(store);
        var copies = Path.Combine(Path.GetDirectoryName(Original)!, "Opened");
        var before = Everything();

        var copy = task.CopyOldVersion(saved, "a.txt", copies, CancellationToken.None)!;

        Assert.StartsWith(copies, copy, StringComparison.Ordinal);
        Assert.Equal(("a.txt", "a"), (Path.GetFileName(copy), File.ReadAllText(copy)));
        Assert.True(File.GetAttributes(copy).HasFlag(FileAttributes.ReadOnly));
        File.SetAttributes(copy, FileAttributes.Normal);
        File.WriteAllText(copy, "changed");
        Assert.Equal(before, Everything());

        Assert.Null(task.CopyOldVersion(saved, "../a.txt", copies, CancellationToken.None));
        Assert.Null(task.CopyOldVersion(saved, "none.txt", copies, CancellationToken.None));
        using var stopped = new CancellationTokenSource();
        stopped.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => task.CopyOldVersion(saved, "a.txt", copies, stopped.Token));
        Assert.Single(Directory.GetDirectories(copies)); // nothing is left of the one that was given up
        Directory.Move(Backup, Backup + " away");
        Assert.Null(task.CopyOldVersion(saved, "a.txt", copies, CancellationToken.None));
        Directory.Move(Backup + " away", Backup);
    }

    /// <summary>R-PLC-004: reading the original ends for its drive, and the drive of the checkpoint is free meanwhile.</summary>
    [Fact]
    public async Task AComparisonLetsItsDrivesGo()
    {
        var (partitions, home) = Drives();
        using var store = Open();
        using var scanner = new Held();
        var removal = new Removal();
        var (task, work, _) = CreateWithWork(
            store, Original, Path.Combine(home, "Docs"), partitions: partitions, removal: removal, scanner: scanner, purpose: TaskPurpose.Checkpoint);
        foreach (var name in (string[])["a.txt", "b.txt"])
        {
            File.WriteAllText(Path.Combine(Original, name), name);
        }

        Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
        var saved = Assert.Single(task.Checkpoints());
        foreach (var file in Directory.GetFiles(Original, "*.txt"))
        {
            File.SetLastWriteTimeUtc(file, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        }

        var camera = Original + Path.DirectorySeparatorChar;
        partitions.Connected.Add(new Partition(camera, "CAMERA", "P2", "H2", null, "exFAT", 4));
        scanner.Holds = true;
        var comparing = Task.Run(() => task.Compare(saved, null, null, CancellationToken.None));
        Assert.True(scanner.Reading.Wait(TimeSpan.FromSeconds(30)));
        using (var other = work.Begin(home))
        {
            Assert.NotNull(other);
            Assert.False(other.NoNewFile.IsCancellationRequested);
        }

        removal.Announce(home); // answered at once, since nothing is open there
        Assert.False(comparing.IsCompleted);
        var announced = Task.Run(() => removal.Announce(camera));
        Assert.True(SpinWait.SpinUntil(() => IsRefused(work, Original), TimeSpan.FromSeconds(30)));
        scanner.GoOn.Set();
        await announced;

        var result = await comparing;
        Assert.Equal(ComparisonState.Stopped, result.State);
        Assert.Equal([FileChange.Unknown, FileChange.Unknown], result.Files.Select(f => f.Change));
    }

    private (StoredTask Task, TaskCheckpoint Saved) Saved(IStore store)
    {
        var task = Create(store, Original, Backup, purpose: TaskPurpose.Checkpoint);
        File.WriteAllText(Path.Combine(Original, "a.txt"), "a");
        File.WriteAllText(Path.Combine(Original, "b.txt"), "b");
        task.RunOne(null, CancellationToken.None);
        return (task, Assert.Single(task.Checkpoints()));
    }

    /// <summary>Every file of both places, with its time and contents.</summary>
    private string[] Everything() =>
        [.. new[] { Original, Backup }.SelectMany(r => Directory.GetFileSystemEntries(r, "*", SearchOption.AllDirectories)).Order()
            .Select(f => $"{f} {File.GetLastWriteTimeUtc(f):O} {(File.Exists(f) ? File.ReadAllText(f) : "")}")];

    /// <summary>Waits before the first file is read.</summary>
    private sealed class Held : IScanner, IDisposable
    {
        private readonly FolderScanner _scanner = new();

        public bool Holds { get; set; }

        public ManualResetEventSlim Reading { get; } = new();

        public ManualResetEventSlim GoOn { get; } = new();

        public ScanResult Scan(string root, CancellationToken cancellationToken) => _scanner.Scan(root, cancellationToken);

        public FileEntry? Find(string root, string path)
        {
            if (Holds)
            {
                Reading.Set();
                GoOn.Wait(TimeSpan.FromSeconds(30));
            }

            return _scanner.Find(root, path);
        }

        public bool IsPresent(string root) => _scanner.IsPresent(root);

        public void Dispose()
        {
            Reading.Dispose();
            GoOn.Dispose();
        }
    }
}
