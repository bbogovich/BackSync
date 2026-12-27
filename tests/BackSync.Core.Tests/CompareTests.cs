using System.Security.Cryptography;
using System.Text;

namespace BackSync.Core.Tests;

/// <summary>What was deleted or changed since a checkpoint, with real folders (R-RST-001).</summary>
public sealed class CompareTests : IDisposable
{
    private static readonly DateTime Written = new(2026, 11, 29, 8, 30, 0, DateTimeKind.Utc);

    private readonly string _root = Directory.CreateTempSubdirectory("backsync-test-").FullName;
    private readonly string _original;
    private readonly List<CheckpointFile> _then = [];
    private readonly Reads _mover = new();

    public CompareTests()
    {
        _original = Path.Combine(_root, "original");
        Directory.CreateDirectory(_original);
    }

    public void Dispose()
    {
        if (!OperatingSystem.IsWindows())
        {
            foreach (var folder in Directory.GetDirectories(_original))
            {
                File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
        }

        Directory.Delete(_root, true);
    }

    /// <summary>TC-1 (C1, C2, C3, V1): one deleted, one changed, one only touched, one in a folder that cannot be read.</summary>
    [Fact]
    public void DeletedAndChangedFilesAreToldFromTouchedAndHiddenOnes()
    {
        if (OperatingSystem.IsWindows())
        {
            return; // the folder is made unreadable with Unix rights; UnreadableFoldersAndWhatIsBelowThem covers it with a scan
        }

        Saved("deleted.txt", "gone");
        Saved("changed.txt", "old");
        Saved("touched.txt", "same");
        Saved("hidden/secret.txt", "secret");
        Saved("same.txt", "same");
        File.Delete(Full("deleted.txt"));
        Write("changed.txt", "a new text", Written.AddDays(1));
        Write("touched.txt", "same", Written.AddDays(1));
        File.SetUnixFileMode(Full("hidden"), UnixFileMode.None);

        var (state, files) = Compare();

        Assert.Equal(ComparisonState.Complete, state);
        Assert.Equal(
            [
                ("deleted.txt", FileChange.Deleted, null), ("changed.txt", FileChange.Changed, null), ("touched.txt", FileChange.Same, null),
                ("hidden/secret.txt", FileChange.Unknown, SkipReason.Unreadable), ("same.txt", FileChange.Same, null),
            ],
            files.Select(f => (f.Then.Path, f.Change, f.Reason)));
        Assert.Equal(("changed.txt", 10L, Written.AddDays(1)), (files[1].Now!.Path, files[1].Now!.Size, files[1].Now!.ModifiedUtc));
        Assert.Equal(["touched.txt"], _mover.Paths); // nothing is read that size and time already tell
    }

    /// <summary>C2: two seconds are the time step of FAT; an hour is what daylight saving makes of it.</summary>
    [Theory]
    [InlineData(2, "text", FileChange.Same, 0)]
    [InlineData(-2, "text", FileChange.Same, 0)]
    [InlineData(2, "TEXT", FileChange.Same, 0)] // the price of not reading every file
    [InlineData(3, "text", FileChange.Same, 1)]
    [InlineData(3600, "text", FileChange.Same, 1)]
    [InlineData(-3600, "TEXT", FileChange.Changed, 1)]
    [InlineData(0, "longer", FileChange.Changed, 0)]
    public void ContentsDecideWhenOnlyTheTimeDiffers(int seconds, string now, FileChange expected, int read)
    {
        Saved("a.txt", "text");
        Write("a.txt", now, Written.AddSeconds(seconds));

        Assert.Equal(expected, Assert.Single(Compare().Files).Change);
        Assert.Equal(read, _mover.Paths.Count);
    }

    /// <summary>C1: a file under another name or replaced by a folder is not in the folder; other spellings of one name are.</summary>
    [Fact]
    public void NamesAreComparedAsWindowsDoes()
    {
        Saved("Old name.txt", "a");
        Saved("Caf\u00e9/Photo.JPG", "b");
        Saved("thing", "c");
        Saved("folder/x.txt", "d");
        Directory.Delete(_original, true);
        Write("new name.txt", "a", Written);
        Write("cafe\u0301/photo.jpg", "b", Written);
        Write("thing/y.txt", "c", Written);
        Write("folder", "d", Written);

        Assert.Equal([FileChange.Deleted, FileChange.Same, FileChange.Deleted, FileChange.Deleted], Compare().Files.Select(f => f.Change));
    }

    /// <summary>C3 and what is like it: links are not followed, and a file that is only online is not fetched.</summary>
    [Fact]
    public void WhatTheScanLeavesOutIsUnknown()
    {
        foreach (var path in (string[])["link/a.txt", "online.txt", "closed/deep/b.txt", "closed too.txt", "left/c.txt"])
        {
            _then.Add(new CheckpointFile(path, 1, Written, "00"));
        }

        var scan = new ScanResult(
            true, [new FileEntry("closed", true, 0, Written)],
            [new("link", SkipReason.Link), new("online.txt", SkipReason.OnlineOnly), new("Closed", SkipReason.Unreadable)]) { LeftOut = ["left"] };

        var files = Compare(new Scans(() => scan)).Files;

        Assert.Equal(
            [
                (FileChange.Unknown, SkipReason.Link), (FileChange.Unknown, SkipReason.OnlineOnly), (FileChange.Unknown, SkipReason.Unreadable),
                (FileChange.Deleted, null), (FileChange.Unknown, null),
            ],
            files.Select(f => (f.Change, f.Reason)));
    }

    /// <summary>A drive that is pulled out looks like an empty folder at some moments.</summary>
    [Fact]
    public void NothingIsDeletedInAnOriginalThatIsAway()
    {
        Saved("a.txt", "a");
        var gone = new Scans(() => new ScanResult(true, [], [])) { IsThere = false };
        Assert.Equal((ComparisonState.OriginalAway, FileChange.Unknown), Only(Compare(gone)));

        Directory.Delete(_original, true);
        Assert.Equal((ComparisonState.OriginalAway, FileChange.Unknown), Only(Compare()));
        Directory.CreateDirectory(_original);
        Assert.Equal((ComparisonState.Complete, FileChange.Deleted), Only(Compare()));
    }

    [Fact]
    public void WhenTheOriginalGoesAwayWhileFilesAreReadTheRestIsUnknown()
    {
        Saved("a.txt", "a");
        Saved("b.txt", "b");
        Saved("c.txt", "c");
        File.Delete(Full("a.txt"));
        Write("b.txt", "B", Written.AddDays(1));
        Write("c.txt", "C", Written.AddDays(1));
        var scanner = new Scans(() => new FolderScanner().Scan(_original, default));
        _mover.Before = path =>
        {
            scanner.IsThere = false;
            throw new IOException("The device is not ready.");
        };

        var (state, files) = Compare(scanner);

        Assert.Equal(ComparisonState.OriginalAway, state);
        Assert.Equal([FileChange.Deleted, FileChange.Unknown, FileChange.Unknown], files.Select(f => f.Change));
        Assert.Single(_mover.Paths); // a network folder would keep it waiting for each of them
    }

    [Fact]
    public void AFileThatCannotBeReadIsUnknownAndTheOthersAreCompared()
    {
        Saved("a.txt", "a");
        Saved("b.txt", "b");
        Saved("c.txt", "c");
        Write("a.txt", "A", Written.AddDays(1));
        Write("b.txt", "B", Written.AddDays(1));
        Write("c.txt", "C", Written.AddDays(1));
        _mover.Before = path =>
        {
            if (path == "a.txt")
            {
                throw new FileInUseException(new IOException());
            }

            if (path == "b.txt")
            {
                throw new UnauthorizedAccessException();
            }
        };

        Assert.Equal(
            [(FileChange.Unknown, SkipReason.InUse), (FileChange.Unknown, SkipReason.Unreadable), (FileChange.Changed, null)],
            Compare().Files.Select(f => (f.Change, f.Reason)));
    }

    /// <summary>C6, SCR-REST-01.S2: what size and time tell is there before anything is read.</summary>
    [Fact]
    public void TheFirstResultsDoNotWaitForReading()
    {
        Saved("a.txt", "a");
        Saved("b.txt", "b");
        File.Delete(Full("b.txt"));
        Write("a.txt", "A", Written.AddDays(1));
        List<string> seen = [];
        var files = Rows();

        new SyncEngine(new FolderScanner(), _mover, new FakeRoom(() => null), TimeProvider.System).Compare(
            _original, files, () => seen.Add($"{files[0].Change} {files[1].Change} {_mover.Paths.Count}"), i => seen.Add($"{i} {files[i].Change}"), default);

        Assert.Equal(["ToBeRead Deleted 0", "0 Changed"], seen);
    }

    [Fact]
    public void ItStopsWhenAskedToAndWhatWasNotReadIsUnknown()
    {
        Saved("a.txt", "a");
        Saved("b.txt", "b");
        Write("a.txt", "A", Written.AddDays(1));
        Write("b.txt", "B", Written.AddDays(1));
        using var stop = new CancellationTokenSource();
        _mover.Before = _ => stop.Cancel();

        var (state, files) = Compare(cancellationToken: stop.Token);

        Assert.Equal(ComparisonState.Stopped, state);
        Assert.All(files, f => Assert.Equal(FileChange.Unknown, f.Change));
        Assert.Single(_mover.Paths);
    }

    /// <summary>The list comes from a drive that others can write to.</summary>
    [Fact]
    public void AFileOfACheckpointIsFoundOnlyInItsFolder()
    {
        var place = Directory.CreateDirectory(Path.Combine(_root, "place")).FullName;
        Write("a.txt", "a", Written);
        Write("b/c.txt", "c", Written);
        var store = new CheckpointStore();
        var task = Guid.NewGuid();
        new SyncEngine(new FolderScanner(), new FileMover(), new FakeRoom(() => null), TimeProvider.System)
            .RunCheckpoint(_original, place, store, task, "Docs", null, null, default);
        var saved = Assert.Single(store.List(place, task));
        var folder = Path.Combine(place, saved.Folder);
        File.WriteAllText(Path.Combine(place, "outside.txt"), "x");

        Assert.Equal(folder, store.FolderWith(place, saved, "a.txt"));
        Assert.Equal(folder, store.FolderWith(place, saved, "b/c.txt"));
        Assert.Null(store.FolderWith(place, saved, "../../../outside.txt"));
        Assert.Null(store.FolderWith(place, saved, Path.Combine(place, "outside.txt")));
        Assert.Null(store.FolderWith(place, saved, "b"));
        Assert.Null(store.FolderWith(place, saved, "none/a.txt"));
        if (!OperatingSystem.IsWindows())
        {
            Directory.CreateSymbolicLink(Path.Combine(folder, "way out"), place);
            File.CreateSymbolicLink(Path.Combine(folder, "way.txt"), Path.Combine(place, "outside.txt"));
            Assert.Null(store.FolderWith(place, saved, "way out/outside.txt"));
            Assert.Null(store.FolderWith(place, saved, "way.txt"));
        }

        File.SetAttributes(Path.Combine(folder, "a.txt"), FileAttributes.Normal);
        File.SetAttributes(Path.Combine(folder, "b", "c.txt"), FileAttributes.Normal);
    }

    private static (ComparisonState, FileChange) Only((ComparisonState State, FileSinceCheckpoint[] Files) result) =>
        (result.State, Assert.Single(result.Files).Change);

    private (ComparisonState State, FileSinceCheckpoint[] Files) Compare(IScanner? scanner = null, CancellationToken cancellationToken = default)
    {
        var files = Rows();
        var state = new SyncEngine(scanner ?? new FolderScanner(), _mover, new FakeRoom(() => null), TimeProvider.System)
            .Compare(_original, files, null, null, cancellationToken);
        return (state, files);
    }

    private FileSinceCheckpoint[] Rows() => [.. _then.Select(f => new FileSinceCheckpoint(f, FileChange.Unknown))];

    private string Full(string path) => Path.Combine(_original, path);

    /// <summary>A file that is in the checkpoint, and in the original as it was then.</summary>
    private void Saved(string path, string text)
    {
        Write(path, text, Written);
        _then.Add(new CheckpointFile(path, text.Length, Written, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))));
    }

    private void Write(string path, string text, DateTime modified)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Full(path))!);
        File.WriteAllText(Full(path), text);
        File.SetLastWriteTimeUtc(Full(path), modified);
    }

    private sealed class Scans(Func<ScanResult> scan) : IScanner
    {
        public bool IsThere { get; set; } = true;

        public ScanResult Scan(string root, CancellationToken cancellationToken) => scan();

        public FileEntry? Find(string root, string path) => new FolderScanner().Find(root, path);

        public bool IsPresent(string root) => IsThere;
    }

    /// <summary>Notes which files are read.</summary>
    private sealed class Reads : WrappedMover
    {
        public List<string> Paths { get; } = [];

        public Action<string>? Before { get; set; }

        public override string Hash(string root, string path, CancellationToken cancellationToken)
        {
            Paths.Add(path);
            Before?.Invoke(path);
            return base.Hash(root, path, cancellationToken);
        }
    }
}
