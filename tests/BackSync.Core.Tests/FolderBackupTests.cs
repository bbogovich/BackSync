namespace BackSync.Core.Tests;

/// <summary>The engine with the real scanner and file mover, on temporary folders.</summary>
public sealed class FolderBackupTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("backsync-test-").FullName;
    private readonly string _original;
    private readonly string _backup;

    public FolderBackupTests()
    {
        _original = Path.Combine(_root, "original");
        _backup = Path.Combine(_root, "backup");
        Directory.CreateDirectory(_original);
        Directory.CreateDirectory(_backup);
    }

    public void Dispose() => Directory.Delete(_root, true);

    private RunResult Run() =>
        new SyncEngine(new FolderScanner(), new FileMover(), new FakeRoom())
            .RunBackup(_original, _backup, new(Guid.NewGuid(), "Photos", DateTime.UtcNow, 30), null, null, default);

    private static void Write(string root, string path, string contents, DateTime modifiedUtc)
    {
        var full = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, contents);
        File.SetLastWriteTimeUtc(full, modifiedUtc);
    }

    /// <summary>Everything but BackSync's own folder.</summary>
    private static string[] Describe(string root) =>
        [.. new DirectoryInfo(root).EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
            .Where(i => !Path.GetRelativePath(root, i.FullName).StartsWith(".backsync", StringComparison.Ordinal))
            .Select(i => Path.GetRelativePath(root, i.FullName) + "|"
                + (i is FileInfo f ? File.ReadAllText(f.FullName) + "|" + f.LastWriteTimeUtc.Ticks : "folder"))
            .Order(StringComparer.Ordinal)];

    /// <summary>R-BAK-001.TC-1 without removals: additions, changes, and a file changed in the backup.</summary>
    [Fact]
    public void TheBackupEqualsTheOriginalAfterwards()
    {
        var time = new DateTime(2020, 2, 29, 8, 30, 15, DateTimeKind.Utc);
        Write(_original, "letter.txt", "one", time);
        Write(_original, "photos/2020/a.jpg", "picture", time);
        Directory.CreateDirectory(Path.Combine(_original, "empty"));
        Assert.Equal(2, Run().Copied);
        Assert.Equal(Describe(_original), Describe(_backup));

        Write(_original, "letter.txt", "one and two", time.AddDays(1));
        Write(_original, "photos/b.jpg", "new", time);
        Write(_backup, "photos/2020/a.jpg", "scribble", time.AddDays(2));
        var before = Describe(_original);

        var result = Run();

        Assert.Equal((RunOutcome.Complete, 1, 2), (result.Outcome, result.Copied, result.Replaced));
        Assert.Equal(before, Describe(_original));
        Assert.Equal(before, Describe(_backup));
        Assert.Equal(["letter.txt", "photos/2020/a.jpg"], new FileMover().SetAside.List(_backup).Select(f => f.Path).Order());
        Assert.Equal(0, Run().Copied + Run().Replaced);
    }

    [Fact]
    public void AStoppedCopyLeavesNothingBehind()
    {
        Write(_original, "a", "contents", DateTime.UtcNow);

        Assert.Throws<OperationCanceledException>(
            () => new FileMover().CopyFile(_original, _backup, "a", null, new CancellationToken(true)));
        Assert.Empty(Directory.EnumerateFileSystemEntries(_backup));
    }

    [Fact]
    public void ACopyNeverOverwritesUnlessItIsAReplacement()
    {
        Write(_original, "a", "new", DateTime.UtcNow);
        Write(_backup, "a", "old", DateTime.UtcNow);

        Assert.Throws<IOException>(() => new FileMover().CopyFile(_original, _backup, "a", null, default));
        Assert.Equal("old", File.ReadAllText(Path.Combine(_backup, "a")));
        Assert.Single(Directory.EnumerateFileSystemEntries(_backup));
    }

    /// <summary>R-SCN-001.TC-3, first part: a link to its own parent ends the scan, not the program (C4).</summary>
    [Fact]
    public void LinksAreSkippedAndNotFollowed()
    {
        Write(_original, "a", "x", DateTime.UtcNow);
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(_original, "loop"), _original);
        }
        catch (Exception e) when (OperatingSystem.IsWindows() && e is IOException or UnauthorizedAccessException)
        {
            return; // Windows without developer mode does not allow links to be made
        }

        var result = Run();

        Assert.Equal(1, result.Copied);
        Assert.Equal(new SkippedPath("loop", SkipReason.Link), Assert.Single(result.Skipped));
    }

    [Fact]
    public void AMissingFolderIsAbsent()
    {
        Assert.False(new FolderScanner().Scan(Path.Combine(_root, "nothing"), default).IsPresent);
    }

    /// <summary>R-SCN-001.C3: markers stay where they are, also that of a place inside another.</summary>
    [Fact]
    public void MarkersAreNotCopied()
    {
        var mover = new FileMover();
        var (original, backup) = (Guid.NewGuid(), Guid.NewGuid());
        Write(_original, "inner/a", "x", DateTime.UtcNow);
        mover.WriteMarker(_original, original);
        mover.WriteMarker(Path.Combine(_original, "inner"), Guid.NewGuid());
        mover.WriteMarker(_backup, backup);

        var result = Run();

        Assert.Equal((RunOutcome.Complete, 1, 0), (result.Outcome, result.Copied, result.Replaced));
        Assert.Equal(original, new PlaceFolders().Look(_original).MarkerId);
        Assert.Equal(backup, new PlaceFolders().Look(_backup).MarkerId);
        Assert.False(Directory.Exists(Path.Combine(_backup, "inner", ".backsync")));
    }
}
