using System.Security.Cryptography;

namespace BackSync.Core.Tests;

/// <summary>R-CPY-001: copying a file safely, with real files.</summary>
public sealed class CopyTests : IDisposable
{
    private const int Size = 2_500_000; // several pieces
    private static readonly DateTime Time = new(2020, 2, 29, 8, 30, 15, DateTimeKind.Utc);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Photos", new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc), 30);

    private readonly string _root = Directory.CreateTempSubdirectory("backsync-copy-").FullName;
    private readonly string _original;
    private readonly string _backup;

    public CopyTests()
    {
        _original = Directory.CreateDirectory(Path.Combine(_root, "original")).FullName;
        _backup = Directory.CreateDirectory(Path.Combine(_root, "backup")).FullName;
    }

    public void Dispose() => Directory.Delete(_root, true);

    private static RunResult Run(string original, string backup, FileMover mover, IDriveRoom? room = null) =>
        new SyncEngine(new FolderScanner(), mover, room ?? new FakeRoom()).RunBackup(
            original, backup, new MemoryStore(), Guid.Empty, Rule, null, null, null, default);

    private static byte[] Bytes(int size, int seed)
    {
        var bytes = new byte[size];
        new Random(seed).NextBytes(bytes);
        return bytes;
    }

    private static string Write(string root, string path, byte[] contents, DateTime modifiedUtc)
    {
        var full = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, contents);
        File.SetLastWriteTimeUtc(full, modifiedUtc);
        return full;
    }

    private string[] Parts() => Directory.GetFiles(_backup, "*.backsync-part", new EnumerationOptions
    {
        RecurseSubdirectories = true, AttributesToSkip = 0,
    });

    /// <summary>TC-1 (C1, C2, C6): the drive goes away after any number of bytes, or before they are safely on it.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1024 * 1024)]
    [InlineData(1_700_000)]
    [InlineData(Size - 1)]
    [InlineData(Size)]
    public void ADestinationThatFailsKeepsTheEarlierVersion(long failAfter)
    {
        var (old, now) = (Bytes(5000, 1), Bytes(Size, 2));
        Write(_original, "photos/a.jpg", now, Time.AddDays(1));
        var target = Write(_backup, "photos/a.jpg", old, Time);

        var result = Run(_original, _backup, new FileMover(new FailingFiles(failAfter)));

        Assert.Equal(new SkippedPath("photos/a.jpg", SkipReason.CopyFailed), Assert.Single(result.Skipped));
        Assert.Equal(old, File.ReadAllBytes(target));
        Assert.Single(Parts()); // the drive went away with it

        result = Run(_original, _backup, new FileMover());

        Assert.Equal((RunOutcome.Complete, 1), (result.Outcome, result.Replaced));
        Assert.Equal(now, File.ReadAllBytes(target));
        Assert.Empty(Parts());
    }

    /// <summary>TC-1 (C6): a leftover goes also when the file is no longer there to be copied; the original is only read.</summary>
    [Fact]
    public void LeftoversAreDeletedInTheBackupOnly()
    {
        Write(_backup, "gone/b.jpg.backsync-part", [1], Time);
        var others = Write(_original, "c.backsync-part", [1], Time);

        Assert.Equal(RunOutcome.Complete, Run(_original, _backup, new FileMover()).Outcome);

        Assert.Empty(Parts());
        Assert.True(File.Exists(others));
    }

    /// <summary>V1: a new version that cannot get its name puts the earlier one back.</summary>
    [Fact]
    public void WhenTheNewVersionCannotGetItsNameTheEarlierOneIsPutBack()
    {
        Write(_original, "a", [1, 2, 3], Time.AddDays(1));
        var target = Write(_backup, "a", [9], Time);
        var mover = new FileMover(new NoNames());

        Assert.Throws<IOException>(() => mover.CopyFile(_original, _backup, "a", Rule, default));

        Assert.Equal([9], File.ReadAllBytes(target));
        Assert.Empty(mover.SetAside.List(_backup));
        Assert.Empty(Parts());
    }

    [Fact]
    public void ACopyReportsWhatItWrote()
    {
        var contents = Bytes(Size, 3);
        Write(_original, "a", contents, Time);

        var copied = new FileMover().CopyFile(_original, _backup, "a", null, default);

        Assert.Equal(new CopiedFile(Size, Time, Time, Convert.ToHexString(SHA256.HashData(contents))), copied);
        Assert.Equal(Time, File.GetLastWriteTimeUtc(Path.Combine(_backup, "a")));
    }

    /// <summary>TC-3 (C4): a file that another program is writing is skipped with its reason; the others are copied.</summary>
    [Fact]
    public void AFileOpenForWritingIsSkippedAsInUse()
    {
        Write(_original, "b", [2], Time);
        var busy = Write(_original, "a", [1], Time);
        using (new FileStream(busy, FileMode.Open, FileAccess.Write, FileShare.None))
        {
            var result = Run(_original, _backup, new FileMover());

            Assert.Equal((RunOutcome.CompleteWithSkips, 1), (result.Outcome, result.Copied));
            Assert.Equal(new SkippedPath("a", SkipReason.InUse), Assert.Single(result.Skipped));
        }

        Assert.Equal((RunOutcome.Complete, 1), (Run(_original, _backup, new FileMover()).Outcome, Directory.GetFiles(_backup, "a").Length));
    }

    /// <summary>TC-3 (C5): once it is read, the original can be saved by others, however long the drive still takes.</summary>
    [Fact]
    public void TheOriginalIsFreeAsSoonAsItIsRead()
    {
        var path = Write(_original, "a", [1], Time);
        var wasFree = false;
        var mover = new FileMover(new Hooked(() =>
        {
            using var other = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None);
            wasFree = true;
        }));

        mover.CopyFile(_original, _backup, "a", null, default);

        Assert.True(wasFree);
    }

    /// <summary>TC-3 (C7): with too little room nothing is written, and the missing amount is named.</summary>
    [Theory]
    [InlineData(50, 0.5)] // 1% of 50 GB
    [InlineData(4000, 1)] // 1 GB
    public void WithTooLittleRoomTheRunDoesNotStart(long driveGigabytes, double keptFreeGigabytes)
    {
        const long gigabyte = 1L << 30;
        Write(_original, "a", new byte[1000], Time);
        Write(_original, "folder/b", new byte[500], Time.AddDays(1));
        Write(_backup, "folder/b", new byte[400], Time);
        var kept = (long)(keptFreeGigabytes * gigabyte);

        var result = Run(_original, _backup, new FileMover(), Room(1500 + kept - 7));

        Assert.Equal((RunOutcome.Failed, 7L), (result.Outcome, result.MissingBytes));
        Assert.False(File.Exists(Path.Combine(_backup, "a")));
        Assert.Equal(400, new FileInfo(Path.Combine(_backup, "folder", "b")).Length);
        Assert.Equal(RunOutcome.Complete, Run(_original, _backup, new FileMover(), Room(1500 + kept)).Outcome);

        FakeRoom Room(long free) => new(() => new DriveRoom(free, driveGigabytes * gigabyte));
    }

    /// <summary>C7: a drive that others fill during the run; a file that no longer fits is skipped, a smaller one is copied.</summary>
    [Fact]
    public void RoomIsCheckedAgainBeforeEachFile()
    {
        Write(_original, "a", new byte[1000], Time);
        Write(_original, "b", new byte[10], Time);
        var asked = 0;
        var room = new FakeRoom(() => new DriveRoom(asked++ == 0 ? 5000 : 500, 10_000));

        var result = Run(_original, _backup, new FileMover(), room);

        Assert.Equal((RunOutcome.CompleteWithSkips, 1), (result.Outcome, result.Copied));
        Assert.Equal(new SkippedPath("a", SkipReason.NoRoom), Assert.Single(result.Skipped));
    }

    /// <summary>C7 with keepDays 0: what is replaced directly makes room for the files after it.</summary>
    [Fact]
    public void RoomThatIsFreedByReplacingCounts()
    {
        Write(_original, "a", new byte[100], Time.AddDays(1));
        Write(_original, "b", new byte[100], Time.AddDays(1));
        Write(_backup, "a", new byte[90], Time);
        Write(_backup, "b", new byte[90], Time);
        var engine = new SyncEngine(new FolderScanner(), new FileMover(), new FakeRoom(() => new DriveRoom(100, 0)));

        var kept = engine.RunBackup(_original, _backup, new MemoryStore(), Guid.Empty, Rule, null, null, null, default);
        var direct = engine.RunBackup(
            _original, _backup, new MemoryStore(), Guid.Empty, Rule with { KeepDays = 0 }, null, null, null, default);

        Assert.Equal((RunOutcome.Failed, 100L), (kept.Outcome, kept.MissingBytes));
        Assert.Equal(10, direct.MissingBytes);
    }

    private sealed class NoNames : DestinationFiles
    {
        public override void Move(string from, string to, bool overwrite)
        {
            if (from.EndsWith(".backsync-part", StringComparison.Ordinal))
            {
                throw new IOException("Refused.");
            }

            base.Move(from, to, overwrite);
        }
    }

    private sealed class Hooked(Action beforeTime) : DestinationFiles
    {
        public override void SetModified(string path, DateTime modifiedUtc)
        {
            beforeTime();
            base.SetModified(path, modifiedUtc);
        }
    }
}
