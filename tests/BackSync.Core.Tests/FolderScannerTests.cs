namespace BackSync.Core.Tests;

/// <summary>R-SCN-001: what a listing holds, and what is concluded from what it could not see.</summary>
public sealed class FolderScannerTests : IDisposable
{
    private static readonly DateTime Time = new(2020, 7, 1, 8, 30, 14, DateTimeKind.Utc);

    private readonly string _root = Directory.CreateTempSubdirectory("backsync-scan-").FullName;
    private readonly string _original;
    private readonly string _backup;

    public FolderScannerTests()
    {
        _original = Directory.CreateDirectory(Path.Combine(_root, "original")).FullName;
        _backup = Directory.CreateDirectory(Path.Combine(_root, "backup")).FullName;
    }

    public void Dispose() => Directory.Delete(_root, true);

    private static void Write(string root, string path, string contents = "x")
    {
        var full = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, contents);
        File.SetLastWriteTimeUtc(full, Time);
    }

    private RunResult Run(IFolderLister? lister = null) =>
        new SyncEngine(new FolderScanner(lister ?? new FolderLister()), new FileMover(), new FakeRoom())
            .RunBackup(_original, _backup, new MemoryStore(), Guid.Empty, new(Guid.NewGuid(), "Photos", DateTime.UtcNow, 30), null, null, null, default);

    /// <summary>TC-1: nested, empty and long-named folders, with sizes, times and attributes (C1, C6).</summary>
    [Fact]
    public void AListingHoldsEveryOrdinaryFileAndFolder()
    {
        var longFolder = string.Join('/', Enumerable.Repeat(new string('n', 60), 5));
        Write(_original, "a/b/letter.txt", "hello");
        Write(_original, longFolder + "/deep.txt", "deep");
        Directory.CreateDirectory(Path.Combine(_original, "empty"));

        var scan = new FolderScanner().Scan(_original, default);

        Assert.True(scan.IsPresent);
        Assert.Empty(scan.Skipped);
        List<string> folders = ["a", "a/b", "empty", .. Enumerable.Range(1, 5).Select(n => longFolder[..(n * 61 - 1)])];
        Assert.Equal(
            folders.Order(StringComparer.Ordinal),
            scan.Entries.Where(e => e.IsFolder).Select(e => e.Path).Order(StringComparer.Ordinal));
        Assert.All(scan.Entries, e => Assert.Equal(e.IsFolder, e.Attributes.HasFlag(FileAttributes.Directory)));
        var letter = Assert.Single(scan.Entries, e => e.Path == "a/b/letter.txt");
        Assert.Equal((5L, Time, DateTimeKind.Utc), (letter.Size, letter.ModifiedUtc, letter.ModifiedUtc.Kind));
        Assert.Equal(4, Assert.Single(scan.Entries, e => e.Path == longFolder + "/deep.txt").Size);

        // Long paths are copied too, not only listed.
        Assert.Equal((RunOutcome.Complete, 2), (Run().Outcome, Directory.GetFiles(_backup, "*", SearchOption.AllDirectories).Length));
    }

    /// <summary>TC-1: one name for each common pattern, at the top and further down, in any case (C3).</summary>
    [Theory]
    [InlineData(".backsync")]
    [InlineData(".backsync-drive")]
    [InlineData("BackSync Checkpoints")]
    [InlineData("~$letter.docx")]
    [InlineData("download.tmp")]
    [InlineData("DOWNLOAD.TMP")]
    [InlineData("photo.jpg.backsync-part")]
    [InlineData("Thumbs.db")]
    [InlineData("thumbs.DB")]
    [InlineData("desktop.ini")]
    [InlineData(".DS_Store")]
    [InlineData("._photo.jpg")]
    [InlineData("$RECYCLE.BIN")]
    [InlineData("System Volume Information")]
    public void NamesOfTheCommonPatternsAreLeftOut(string name)
    {
        Write(_original, name);
        Write(_original, "folder/" + name + "/inside.txt");

        var scan = new FolderScanner().Scan(_original, default);

        Assert.Equal("folder", Assert.Single(scan.Entries).Path);
        Assert.Empty(scan.Skipped); // left out on purpose, which is not the same as skipped
    }

    [Theory]
    [InlineData("tmp")]
    [InlineData("a.tmpl")]
    [InlineData("$letter.docx")]
    [InlineData("my desktop.ini")]
    [InlineData(".hidden")]
    [InlineData("BackSync Checkpoints 2")]
    public void SimilarNamesAreListed(string name)
    {
        Write(_original, name);

        Assert.Equal(name, Assert.Single(new FolderScanner().Scan(_original, default).Entries).Path);
    }

    /// <summary>C7: what one side leaves out stays as it is on the other.</summary>
    [Fact]
    public void AFileThatIsLeftOutIsNotTouchedInTheBackup()
    {
        Write(_original, "a.tmp", "new contents");
        Write(_backup, "a.tmp", "old");

        var result = Run();

        Assert.Equal((RunOutcome.Complete, 0, 0), (result.Outcome, result.Copied, result.Replaced));
        Assert.Equal("old", File.ReadAllText(Path.Combine(_backup, "a.tmp")));
    }

    /// <summary>TC-2 and V1: 50 known files in a folder that cannot be read, on either side (C2).</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NothingHappensToFilesOfAnUnreadableFolder(bool inOriginal)
    {
        foreach (var n in Enumerable.Range(1, 50))
        {
            Write(_original, $"locked/{n}.txt", "before");
        }

        Assert.Equal(50, Run().Copied);
        Write(_original, "locked/1.txt", "changed since");
        Write(_original, "other.txt");
        var locked = new UnreadableLister(Path.Combine(inOriginal ? _original : _backup, "locked"));

        var plan = BackupPlanner.Plan(
            new FolderScanner(locked).Scan(_original, default), new FolderScanner(locked).Scan(_backup, default));
        var result = Run(locked);

        Assert.Equal("other.txt", Assert.Single(plan.Actions).Path);
        Assert.Contains(new SkippedPath("locked", SkipReason.Unreadable), plan.Skipped);
        Assert.Equal((RunOutcome.CompleteWithSkips, 1, 0), (result.Outcome, result.Copied, result.Replaced));
        Assert.Equal(50, Directory.GetFiles(Path.Combine(_backup, "locked")).Length);
        Assert.Equal("before", File.ReadAllText(Path.Combine(_backup, "locked", "1.txt")));
    }

    /// <summary>V1 with a real permission; Windows keeps permissions in another way.</summary>
    [Fact]
    public void AFolderWithoutReadPermissionIsUnknown()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            return;
        }

        Write(_original, "locked/a.txt");
        Assert.Equal(1, Run().Copied);
        var folder = Path.Combine(_original, "locked");
        var mode = File.GetUnixFileMode(folder);
        File.SetUnixFileMode(folder, UnixFileMode.None);
        try
        {
            Assert.Equal(new SkippedPath("locked", SkipReason.Unreadable), Assert.Single(Run().Skipped));
            Assert.True(File.Exists(Path.Combine(_backup, "locked", "a.txt")));
        }
        finally
        {
            File.SetUnixFileMode(folder, mode);
        }
    }

    /// <summary>TC-3, second part: a known file that has become online only (C5, C7).</summary>
    [Theory]
    [InlineData(0x1000)] // offline
    [InlineData(0x40000)] // recall on open
    [InlineData(0x400000)] // recall on data access, as OneDrive sets it
    public void AnOnlineOnlyFileIsNotReadAndItsCopyStays(int attribute)
    {
        Write(_original, "report.docx", "one");
        Assert.Equal(1, Run().Copied);
        Write(_original, "report.docx", "changed since");

        var result = Run(new MarkingLister("report.docx", (FileAttributes)attribute));

        // An attempt to read it would have replaced the copy.
        Assert.Equal((RunOutcome.CompleteWithSkips, 0, 0), (result.Outcome, result.Copied, result.Replaced));
        Assert.Equal(new SkippedPath("report.docx", SkipReason.OnlineOnly), Assert.Single(result.Skipped));
        Assert.Equal("one", File.ReadAllText(Path.Combine(_backup, "report.docx")));
    }

    /// <summary>C7, the other way round: the backup's file is the one that is online only.</summary>
    [Fact]
    public void AFileThatIsOnlineOnlyInTheBackupIsNotReplaced()
    {
        Write(_original, "report.docx", "new contents");
        Write(_backup, "report.docx", "old");

        var result = Run(new MarkingLister("report.docx", FileAttributes.Offline, _backup));

        Assert.Equal(new SkippedPath("report.docx", SkipReason.OnlineOnly), Assert.Single(result.Skipped));
        Assert.Equal("old", File.ReadAllText(Path.Combine(_backup, "report.docx")));
    }

    /// <summary>OneDrive marks its folders and local files as reparse points, like links, but they are none.</summary>
    [Fact]
    public void AReparsePointThatIsNoLinkIsListed()
    {
        Write(_original, "OneDrive/a.txt");

        var result = Run(new MarkingLister(null, FileAttributes.ReparsePoint));

        Assert.Equal((RunOutcome.Complete, 1), (result.Outcome, result.Copied));
    }

    /// <summary>Lists real folders, except for one that cannot be read.</summary>
    private sealed class UnreadableLister(string locked) : IFolderLister
    {
        public IReadOnlyList<FolderItem> List(string folder) =>
            folder == locked ? throw new UnauthorizedAccessException() : new FolderLister().List(folder);
    }

    /// <summary>Lists real folders and adds an attribute to the items of a name, or to all, below a folder or everywhere.</summary>
    private sealed class MarkingLister(string? name, FileAttributes attribute, string below = "") : IFolderLister
    {
        public IReadOnlyList<FolderItem> List(string folder) =>
            [.. new FolderLister().List(folder).Select(i =>
                (name is null || i.Name == name) && folder.StartsWith(below, StringComparison.Ordinal)
                    ? i with { Attributes = i.Attributes | attribute }
                    : i)];
    }
}
