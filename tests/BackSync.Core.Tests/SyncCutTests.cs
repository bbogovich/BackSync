using System.Diagnostics;

namespace BackSync.Core.Tests;

/// <summary>R-SYN-003.TC-1 and TC-3: two-way runs that end early, with real files.</summary>
public sealed class SyncCutTests : IDisposable
{
    private static readonly DateTime Time = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Papers", Time, 30);

    private readonly string _root = Directory.CreateTempSubdirectory("backsync-cut-").FullName;
    private readonly Guid _link = Guid.NewGuid();

    public void Dispose() => Directory.Delete(_root, true);

    private static void Write(string root, string path, string contents, int day = 0)
    {
        var full = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, contents);
        File.SetLastWriteTimeUtc(full, Time.AddDays(day));
    }

    /// <summary>TC-1 (C2, C5, C6, V1): ended before each single change to a side or to the baseline, and started again.</summary>
    [Theory]
    [InlineData(30)]
    [InlineData(0)]
    public void ARunThatEndsAnywhereIsFinishedByTheNext(int keepDays)
    {
        var expected = Try(int.MaxValue, keepDays, out var steps);
        Assert.InRange(steps, 40, 1000);

        for (var n = 0; n < steps; n++)
        {
            Assert.True(expected == Try(n, keepDays, out _), $"Ended before change {n + 1} of {steps}:\n{Try(n, keepDays, out _)}\ninstead of\n{expected}");
        }
    }

    /// <summary>Syncs two sides, changes both, ends the next run after some steps, runs again and describes the result.</summary>
    private string Try(int cutAfter, int keepDays, out int steps)
    {
        var home = Directory.CreateDirectory(Path.Combine(_root, Guid.NewGuid().ToString())).FullName;
        var a = Directory.CreateDirectory(Path.Combine(home, "a")).FullName;
        var b = Directory.CreateDirectory(Path.Combine(home, "b")).FullName;
        using var store = new MemoryStore();
        var rule = Rule with { KeepDays = keepDays };
        foreach (var path in (string[])["same", "edited-a", "edited-b", "gone-a", "gone-b", "gone-both", "both", "asked", "old/1", "old/deep/2", "mixed/old"])
        {
            Write(a, path, "first " + path);
        }

        Assert.Equal(RunOutcome.Complete, Run(new FileMover()).Outcome);

        Write(a, "edited-a", "second", 1);
        Write(b, "edited-b", "second", 1);
        File.Delete(Path.Combine(a, "gone-a"));
        File.Delete(Path.Combine(b, "gone-b"));
        File.Delete(Path.Combine(a, "gone-both"));
        File.Delete(Path.Combine(b, "gone-both"));
        Write(a, "both", "equal", 1);
        Write(b, "both", "equal", 2);
        Write(a, "asked", "mine", 1);
        Write(b, "asked", "yours", 1);
        Directory.Delete(Path.Combine(a, "old"), true);
        Directory.Delete(Path.Combine(b, "mixed"), true);
        Write(a, "mixed/new", "new");
        Write(a, "new/deep/1", "new");
        Write(b, "new-b/1", "new");
        Directory.CreateDirectory(Path.Combine(b, "new-b", "empty"));

        var cut = new Cut(cutAfter);
        store.BeforeWrite = cut.Step;
        try
        {
            Run(new CutMover(cut));
        }
        catch (PowerCutException)
        {
        }

        steps = cut.Steps;
        store.BeforeWrite = null;
        var result = Run(new FileMover());

        // A second run has nothing left to do.
        var plan = SyncPlanner.Plan(new FolderScanner().Scan(a, default), new FolderScanner().Scan(b, default), store.GetBaseline(_link));
        Assert.Empty(plan.Steps);
        Assert.Empty(plan.Agreed);
        Assert.Empty(plan.Forgotten);
        if (keepDays > 0)
        {
            var aside = new FileMover().SetAside;
            Assert.Equal(["edited-b", "gone-b", "mixed/old"], aside.List(a).Select(f => f.Path).Distinct().Order());
            Assert.Equal(["edited-a", "gone-a", "old/1", "old/deep/2"], aside.List(b).Select(f => f.Path).Distinct().Order());
        }

        var state = string.Join('\n', [Describe(a), Describe(b), .. store.GetBaseline(_link).Select(e => e.ToString()), .. result.Questions.Select(q => q.ToString()), result.Outcome.ToString()]);
        Directory.Delete(home, true);
        return state;

        RunResult Run(IFileMover mover) =>
            new SyncEngine(new FolderScanner(), mover, new FakeRoom()).RunSync(a, b, store, _link, rule, null, default);
    }

    private static string Describe(string root) => string.Join(
        '\n',
        Directory.EnumerateFileSystemEntries(root, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
            .Select(f => (Path: Path.GetRelativePath(root, f), Full: f))
            .Where(f => !f.Path.StartsWith(".backsync", StringComparison.Ordinal))
            .OrderBy(f => f.Path, StringComparer.Ordinal)
            .Select(f => File.Exists(f.Full) ? $"{f.Path}: {File.ReadAllText(f.Full)} {File.GetLastWriteTimeUtc(f.Full):O}" : f.Path));

    /// <summary>TC-3 (C4), second part, for a copy and for a comparison: both are given up within 2 seconds.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StoppingALargeFileTakesLessThanTwoSeconds(bool isOnBothSides)
    {
        var a = Directory.CreateDirectory(Path.Combine(_root, "a")).FullName;
        var b = Directory.CreateDirectory(Path.Combine(_root, "b")).FullName;
        foreach (var side in isOnBothSides ? (string[])[a, b] : [a])
        {
            using var large = File.Create(Path.Combine(side, "large"));
            large.SetLength(2L << 30);
        }

        using var store = new MemoryStore();
        using var stop = new CancellationTokenSource();
        var started = new TaskCompletionSource();
        var run = Task.Run(() => new SyncEngine(new FolderScanner(), new FileMover(), new FakeRoom())
            .RunSync(a, b, store, _link, Rule, new Started(started), stop.Token));
        await Task.WhenAny(started.Task, run);
        await Task.Delay(100);
        Assert.False(run.IsCompleted);

        var clock = Stopwatch.StartNew();
        await stop.CancelAsync();
        var result = await run;

        Assert.InRange(clock.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(2));
        Assert.Equal((RunOutcome.Stopped, 0), (result.Outcome, result.Copied));
        Assert.Equal(isOnBothSides ? ["large"] : [], Directory.EnumerateFileSystemEntries(b).Select(Path.GetFileName));
        Assert.Empty(store.GetBaseline(_link));
    }

    /// <summary>C1: looking at one path says the same as the scan did.</summary>
    [Fact]
    public void AFileIsFoundAgainAsItWasScanned()
    {
        Write(_root, "d/f", "12345");
        var scanner = new FolderScanner();

        Assert.Equal(scanner.Scan(_root, default).Entries.Single(e => e.Path == "d/f"), scanner.Find(_root, "d/f"));
        Assert.True(scanner.Find(_root, "d")!.IsFolder);
        Assert.Null(scanner.Find(_root, "d/none"));
        Assert.Null(scanner.Find(_root, "none/f"));
    }

    /// <summary>R-SYN-001.C8 on a real folder: what the scan leaves out is not removed, nor is its folder.</summary>
    [Fact]
    public void AFolderIsRemovedOnlyWhenItIsEmpty()
    {
        Write(_root, "d/Thumbs.db", "pictures");
        var mover = new FileMover();

        Assert.Equal(["d/Thumbs.db"], new FolderScanner().Scan(_root, default).LeftOut);
        Assert.ThrowsAny<IOException>(() => mover.RemoveFolder(_root, "d"));
        Assert.True(File.Exists(Path.Combine(_root, "d", "Thumbs.db")));

        File.Delete(Path.Combine(_root, "d", "Thumbs.db"));
        mover.RemoveFolder(_root, "d");
        Assert.False(Directory.Exists(Path.Combine(_root, "d")));
    }

    private sealed class Started(TaskCompletionSource started) : IProgress<RunProgress>
    {
        public void Report(RunProgress value) => started.TrySetResult();
    }

    /// <summary>The computer loses power; nothing in the code can deal with it.</summary>
    private sealed class PowerCutException : Exception;

    private sealed class Cut(int after)
    {
        public int Steps { get; private set; }

        public void Step()
        {
            if (Steps == after)
            {
                throw new PowerCutException();
            }

            Steps++;
        }
    }

    /// <summary>Changes real files until the power is cut.</summary>
    private sealed class CutMover(Cut cut) : IFileMover
    {
        private readonly FileMover _mover = new(new CutFiles(cut));

        public void CreateFolder(string root, string path)
        {
            cut.Step();
            _mover.CreateFolder(root, path);
        }

        public CopiedFile CopyFile(string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken, string? target = null) =>
            _mover.CopyFile(fromRoot, toRoot, path, replace, cancellationToken, target);

        public void RemoveFile(string root, string path, SetAsideRule rule) => _mover.RemoveFile(root, path, rule);

        public void RemoveFolder(string root, string path)
        {
            cut.Step();
            _mover.RemoveFolder(root, path);
        }

        public DateTime SetModified(string root, string path, bool isFolder, DateTime modifiedUtc) =>
            _mover.SetModified(root, path, isFolder, modifiedUtc);

        public string Hash(string root, string path, CancellationToken cancellationToken) => _mover.Hash(root, path, cancellationToken);

        public void DeleteLeftover(string root, string path) => _mover.DeleteLeftover(root, path);

        public bool CanWrite(string root) => _mover.CanWrite(root);

        public void WriteMarker(string root, Guid placeId) => _mover.WriteMarker(root, placeId);

        public void WriteDriveMarker(string root, Guid driveId) => _mover.WriteDriveMarker(root, driveId);
    }

    private sealed class CutFiles(Cut cut) : DestinationFiles
    {
        public override FileStream Create(string path)
        {
            cut.Step();
            return base.Create(path);
        }

        public override void SetModified(string path, DateTime modifiedUtc)
        {
            cut.Step();
            base.SetModified(path, modifiedUtc);
        }

        public override void Move(string from, string to, bool overwrite)
        {
            cut.Step();
            base.Move(from, to, overwrite);
        }

        public override void Delete(string path)
        {
            cut.Step();
            base.Delete(path);
        }
    }
}
