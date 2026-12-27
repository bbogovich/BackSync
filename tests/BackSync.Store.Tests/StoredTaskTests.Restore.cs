using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Store.Tests;

/// <summary>Files are put back into real folders, and nothing that is there is lost (R-RST-002).</summary>
public sealed partial class StoredTaskTests
{
    private string Archive => Path.Combine(Folder, "Archive");

    /// <summary>TC-1, C1, C2, V1.</summary>
    [Fact]
    public void WhatIsPutBackIsAsInTheCheckpointAndUndoingLeavesTheFolderAsItWas()
    {
        using var world = new World(Folder);
        Put("changed.txt", "old");
        Put("sub/deep/deleted.txt", "gone");
        Put("same.txt", "same");
        var source = world.Checkpoint(Original, Archive, keepDays: 0);
        Put("changed.txt", "the new one");
        Directory.Delete(Path.Combine(Original, "sub"), true);
        var before = Tree(Original);
        var archive = Tree(Archive);

        var done = world.PutBack(source, Original);

        Assert.Equal((RestoreOutcome.Done, 2, 1), (done.Outcome, done.Restored.Count, done.AlreadyThere));
        Assert.Empty(done.Left);
        Assert.Equal(["changed.txt: old", "same.txt: same", "sub", "sub/deep", "sub/deep/deleted.txt: gone"], Tree(Original));
        Assert.All(world.Files(source), f =>
        {
            var back = new FileInfo(Path.Combine(Original, f.Path));
            Assert.Equal((false, f.ModifiedUtc), (back.IsReadOnly, back.LastWriteTimeUtc));
        });
        var aside = Assert.Single(world.Restorer.Removed());
        Assert.Equal(("changed.txt", 30), (aside.File.Path, aside.DaysLeft));
        Assert.Equal(archive, Tree(Archive));

        var undone = world.Restorer.Undo(done, CancellationToken.None);

        Assert.Equal(RestoreOutcome.Done, undone.Outcome);
        Assert.Empty(undone.Left);
        Assert.Equal(before, Tree(Original));
    }

    /// <summary>What was changed after it was put back is not lost by undoing.</summary>
    [Fact]
    public void UndoingLeavesAFileThatWasChangedSince()
    {
        using var world = new World(Folder);
        Put("a.txt", "old");
        Put("b.txt", "old");
        var source = world.Checkpoint(Original, Archive);
        Put("a.txt", "newer");
        File.Delete(Path.Combine(Original, "b.txt"));
        var done = world.PutBack(source, Original);
        Put("b.txt", "worked on");

        var undone = world.Restorer.Undo(done, CancellationToken.None);

        Assert.Equal([new NotRestored("b.txt", RestoreReason.ChangedSince)], undone.Left);
        Assert.Equal(["a.txt: newer", "b.txt: worked on"], Tree(Original));
    }

    /// <summary>TC-1, C3: contents that are not those of the list go nowhere, and the file is named.</summary>
    [Fact]
    public void ADamagedFileReplacesNothing()
    {
        using var world = new World(Folder);
        Put("a.txt", "old");
        Put("sub/b.txt", "old");
        Put("c.txt", "old");
        var source = world.Checkpoint(Original, Archive);
        Put("a.txt", "the good one");
        Directory.Delete(Path.Combine(Original, "sub"), true);
        Put("c.txt", "changed");
        Damage(source, "a.txt", "bad");
        Damage(source, "sub/b.txt", "bad");

        var done = world.PutBack(source, Original);

        Assert.Equal(
            [new NotRestored("a.txt", RestoreReason.Damaged), new NotRestored("sub/b.txt", RestoreReason.Damaged)],
            done.Left.OrderBy(l => l.Path));
        Assert.Equal(["a.txt: the good one", "c.txt: old"], Tree(Original));
        Assert.Equal("c.txt", Assert.Single(world.Restorer.Removed()).File.Path);
    }

    [Fact]
    public void AFileInUseStaysAndIsNamed()
    {
        using var world = new World(Folder);
        Put("a.txt", "old");
        Put("b.txt", "old");
        var source = world.Checkpoint(Original, Archive);
        Put("a.txt", "open now");
        Put("b.txt", "new");
        using (new FileStream(Path.Combine(Original, "a.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal([new NotRestored("a.txt", RestoreReason.InUse)], world.PutBack(source, Original).Left);
        }

        Assert.Equal(["a.txt: open now", "b.txt: old"], Tree(Original));
    }

    /// <summary>C2: also a file that nobody had seen when the copying began.</summary>
    [Fact]
    public void AFileThatArrivesMeanwhileIsSetAsideToo()
    {
        var files = new Files();
        using var world = new World(Folder, files);
        Put("a.txt", "old");
        var source = world.Checkpoint(Original, Archive, keepDays: 0);
        File.Delete(Path.Combine(Original, "a.txt"));
        files.OnCreate = _ => Put("a.txt", "just made");

        var done = world.PutBack(source, Original);

        Assert.NotNull(Assert.Single(done.Restored).Aside);
        Assert.Equal(["a.txt: old"], Tree(Original));
        files.OnCreate = null;
        world.Restorer.Undo(done, CancellationToken.None);
        Assert.Equal(["a.txt: just made"], Tree(Original));
    }

    /// <summary>When the present file cannot be set aside, it is not replaced.</summary>
    [Fact]
    public void WhatCannotBeSetAsideIsNotReplaced()
    {
        var files = new Files();
        using var world = new World(Folder, files);
        Put("a.txt", "old");
        var source = world.Checkpoint(Original, Archive);
        Put("a.txt", "new");
        files.OnMove = (_, to) =>
        {
            if (to.Contains(".backsync" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException();
            }
        };

        var done = world.PutBack(source, Original);

        Assert.Equal([new NotRestored("a.txt", RestoreReason.Failed)], done.Left);
        Assert.Equal(["a.txt: new"], Tree(Original));
    }

    [Theory]
    [InlineData("../out.txt", RestoreReason.LeadsElsewhere)]
    [InlineData("sub/../../out.txt", RestoreReason.LeadsElsewhere)]
    [InlineData("/out.txt", RestoreReason.LeadsElsewhere)]
    [InlineData("./a.txt", RestoreReason.LeadsElsewhere)]
    [InlineData("", RestoreReason.LeadsElsewhere)]
    [InlineData(".backsync/place.json", RestoreReason.LeadsElsewhere)]
    [InlineData("BackSync Checkpoints/a.txt", RestoreReason.LeadsElsewhere)]
    [InlineData("sub/CON.txt", RestoreReason.NameNotAllowed)]
    [InlineData("a:b.txt", RestoreReason.NameNotAllowed)]
    [InlineData("missing.txt", RestoreReason.NotInCopy)]
    public void APathFromAListIsNotTrusted(string path, RestoreReason reason)
    {
        using var world = new World(Folder);
        Put("a.txt", "a");
        var source = world.Checkpoint(Original, Archive);
        var before = Tree(Folder, all: true);

        var done = world.PutBack(source, Original, [world.Files(source)[0] with { Path = path }]);

        Assert.Equal([new NotRestored(path, reason)], done.Left);
        Assert.Equal(before, Tree(Folder, all: true));
    }

    [Fact]
    public void LongNamesTwinsAndFoldersInTheWayAreNamed()
    {
        using var world = new World(Folder);
        Put("a.txt", "a");
        Put("b/c.txt", "c");
        var source = world.Checkpoint(Original, Archive);
        var files = world.Files(source);
        File.Delete(Path.Combine(Original, "a.txt"));
        Directory.CreateDirectory(Path.Combine(Original, "a.txt"));
        Directory.Delete(Path.Combine(Original, "b"), true);
        Put("b", "a file now");
        var before = Tree(Original);
        var longName = new string('x', 256);

        var done = world.PutBack(
            source, Original,
            [.. files, files[0] with { Path = longName }, files[0] with { Path = "Twin.txt" }, files[0] with { Path = "twin.txt" }]);

        Assert.Equal(
            [
                new("a.txt", RestoreReason.InTheWay), new("b/c.txt", RestoreReason.InTheWay), new(longName, RestoreReason.TooLong),
                new("Twin.txt", RestoreReason.SameName), new("twin.txt", RestoreReason.SameName),
            ],
            done.Left);
        Assert.Equal(before, Tree(Original));
    }

    [Fact]
    public void NoLinkIsFollowed()
    {
        using var world = new World(Folder);
        Put("sub/a.txt", "old");
        Put("b.txt", "old");
        var source = world.Checkpoint(Original, Archive);
        var outside = Path.Combine(Folder, "Outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "b.txt"), "not yours");
        Directory.Delete(Path.Combine(Original, "sub"), true);
        File.Delete(Path.Combine(Original, "b.txt"));
        Directory.CreateSymbolicLink(Path.Combine(Original, "sub"), outside);
        File.CreateSymbolicLink(Path.Combine(Original, "b.txt"), Path.Combine(outside, "b.txt"));

        var done = world.PutBack(source, Original);

        Assert.Equal([RestoreReason.LeadsElsewhere, RestoreReason.LeadsElsewhere], done.Left.Select(l => l.Reason));
        Assert.Equal(["b.txt: not yours"], Tree(outside));
    }

    /// <summary>TC-2, C4.</summary>
    [Fact]
    public void InAnotherFolderNothingIsReplaced()
    {
        using var world = new World(Folder);
        Put("Notes.txt", "from the checkpoint");
        Put("sub/b.txt", "b");
        var source = world.Checkpoint(Original, Archive);
        var other = Path.Combine(Folder, "Other");
        Directory.CreateDirectory(other);
        File.WriteAllText(Path.Combine(other, "Notes.txt"), "mine");
        var before = Tree(other, all: true);

        var done = world.PutBack(source, new RestoreTarget(other));

        Assert.Contains(done.Restored, r => r is { Path: "Notes.txt", Target: "Notes 2.txt", Aside: null });
        Assert.Equal(["Notes 2.txt: from the checkpoint", "Notes.txt: mine", "sub", "sub/b.txt: b"], Tree(other, all: true));
        Assert.False(new FileInfo(Path.Combine(other, "Notes 2.txt")).IsReadOnly);

        var second = world.PutBack(source, new RestoreTarget(other));
        Assert.Contains(second.Restored, r => r.Target == "Notes 3.txt");
        world.Restorer.Undo(second, CancellationToken.None);
        world.Restorer.Undo(done, CancellationToken.None);
        Assert.Equal(before, Tree(other, all: true));
    }

    [Fact]
    public void WithoutEnoughRoomNothingIsBegun()
    {
        using var world = new World(Folder, room: new Room(() => new DriveRoom(3, 1000)));
        Put("a.txt", "12345");
        Put("b.txt", "12345");
        var source = world.Checkpoint(Original, Archive);
        File.Delete(Path.Combine(Original, "a.txt"));
        File.Delete(Path.Combine(Original, "b.txt"));

        var done = world.PutBack(source, Original);

        Assert.Equal(RestoreOutcome.NoRoom, done.Outcome);
        Assert.True(done.MissingBytes >= 7);
        Assert.Empty(Tree(Original));
    }

    /// <summary>Stopped, full or pulled out: each file is the old one or the new one, no part is left, and what was done can be undone.</summary>
    [Theory]
    [InlineData("stop", RestoreOutcome.Stopped)]
    [InlineData("full", RestoreOutcome.Done)]
    [InlineData("source away", RestoreOutcome.SourceAway)]
    public void WhateverEndsItEachFileIsOldOrNew(string what, RestoreOutcome outcome)
    {
        var files = new Files();
        using var world = new World(Folder, files);
        foreach (var name in (string[])["a", "b", "c"])
        {
            Put(name, "old");
        }

        var source = world.Checkpoint(Original, Archive);
        foreach (var name in (string[])["a", "b", "c"])
        {
            Put(name, "the new one");
        }

        using var stop = new CancellationTokenSource();
        files.OnCreate = path =>
        {
            if (!path.Contains(Path.DirectorySeparatorChar + "b.", StringComparison.Ordinal))
            {
                return;
            }

            switch (what)
            {
                case "stop":
                    stop.Cancel();
                    break;
                case "full":
                    throw new IOException("full", OperatingSystem.IsWindows() ? unchecked((int)0x80070070) : 28);
                default:
                    Directory.Move(Archive, Archive + " away");
                    throw new IOException("gone");
            }
        };

        var done = world.PutBack(source, Original, cancel: stop.Token);

        Assert.Equal(outcome, done.Outcome);
        Assert.Contains(done.Restored, r => r.Path == "a");
        Assert.Contains("a: old", Tree(Original));
        Assert.Contains("b: the new one", Tree(Original));
        if (what == "full")
        {
            Assert.Equal([new NotRestored("b", RestoreReason.NoRoom)], done.Left);
        }

        Assert.Equal(3, Tree(Original).Count);
        files.OnCreate = null;
        world.Restorer.Undo(done, CancellationToken.None);
        Assert.Equal(["a: the new one", "b: the new one", "c: the new one"], Tree(Original));
    }

    /// <summary>R-PLC-004: it waits for a run on the same folders, and begins nothing on a drive that is let go.</summary>
    [Fact]
    public async Task ItTakesItsTurn()
    {
        using var world = new World(Folder);
        Put("a.txt", "old");
        var source = world.Checkpoint(Original, Archive);
        Put("a.txt", "new");
        var task = world.Store.GetTasks()[0];
        var link = task.Links[0].Id;
        var run = world.Scheduler.Ask(task.Id, [link]);
        var turn = run.Take(link, CancellationToken.None);
        var putting = Task.Run(() => world.PutBack(source, Original));
        await Task.Delay(300);

        Assert.False(putting.IsCompleted);
        Assert.Equal(["a.txt: new"], Tree(Original));

        turn!.Dispose();
        run.Dispose();
        Assert.Equal(RestoreOutcome.Done, (await putting.WaitAsync(TimeSpan.FromSeconds(20))).Outcome);
        Assert.Equal(["a.txt: old"], Tree(Original));
    }

    private void Put(string path, string text) => PutIn(Original, path, text);

    private static void PutIn(string folder, string path, string text)
    {
        var full = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    /// <summary>Other contents of the same size at the same time: only the fingerprint tells.</summary>
    private static void Damage(RestoreSource source, string path, string text)
    {
        var file = Directory.EnumerateFiles(source.Root, Path.GetFileName(path), SearchOption.AllDirectories).Single();
        var time = File.GetLastWriteTimeUtc(file);
        File.SetAttributes(file, FileAttributes.Normal);
        File.WriteAllText(file, text);
        File.SetLastWriteTimeUtc(file, time);
    }

    /// <summary>Every folder and file with its contents; BackSync's own only when all are asked for.</summary>
    private static List<string> Tree(string folder, bool all = false) =>
    [
        .. Directory.EnumerateFileSystemEntries(folder, "*", SearchOption.AllDirectories)
            .Select(e => (Full: e, Path: Path.GetRelativePath(folder, e).Replace('\\', '/')))
            .Where(e => (all || !e.Path.StartsWith(".backsync", StringComparison.Ordinal)) && !e.Path.StartsWith("data", StringComparison.Ordinal))
            .Select(e => Directory.Exists(e.Full) ? e.Path : $"{e.Path}: {File.ReadAllText(e.Full)}")
            .Order(StringComparer.Ordinal),
    ];

    private sealed class Files : DestinationFiles
    {
        public Action<string>? OnCreate { get; set; }

        public Action<string, string>? OnMove { get; set; }

        public override FileStream Create(string path)
        {
            OnCreate?.Invoke(path);
            return base.Create(path);
        }

        public override void Move(string from, string to, bool overwrite)
        {
            OnMove?.Invoke(from, to);
            base.Move(from, to, overwrite);
        }
    }

    /// <summary>BackSync as the app puts it together, with more than one task.</summary>
    private sealed class World : IDisposable
    {
        private readonly SyncEngine _engine;
        private readonly CheckpointStore _checkpoints = new();

        public World(
            string folder, DestinationFiles? files = null, IDriveRoom? room = null, Partitions? partitions = null, string data = "data",
            TimeProvider? time = null, IScanner? scanner = null)
        {
            Time = time ?? TimeProvider.System;
            Mover = files is null ? new FileMover() : new FileMover(files);
            Store = SqliteStore.Open(Path.Combine(folder, data), Time).Store!;
            History = new HistoryLog((IHistoryStore)Store, Time);
            Drives = new DriveRegistry(Store, partitions ?? new Partitions(), new PlaceFolders(), Mover, Time, History);
            Places = new PlaceRegistry(Store, new PlaceFolders(), Mover, new NoLetters(), Drives, Time);
            Work = new DriveWork(Drives, new Removal(), Time);
            _engine = new SyncEngine(new FolderScanner(new FolderLister(), () => Store.GetSettings().LeaveOut), Mover, new Room(() => null), Time);
            Scheduler = new Scheduler(Store, Places, Work, new FakePower(), Time);
            Restorer = new FileRestorer(
                Store, Places, Work, Scheduler, Mover, _checkpoints, new FolderScanner(), room ?? new Room(() => null), Time, History);
            Checker = new DriveChecker(
                Store, (ICheckStore)Store, Places, Work, Scheduler, Mover, _checkpoints, scanner ?? new FolderScanner(), Time, History);
        }

        public TimeProvider Time { get; }

        public FileMover Mover { get; }

        public IStore Store { get; }

        public PlaceRegistry Places { get; }

        public DriveRegistry Drives { get; }

        public DriveWork Work { get; }

        public Scheduler Scheduler { get; }

        public FileRestorer Restorer { get; }

        public DriveChecker Checker { get; }

        public HistoryLog History { get; }

        public IHistoryStore Happened => (IHistoryStore)Store;

        public StoredTask Start(TaskPurpose purpose, string original, string destination, int keepDays = 30, string name = "Docs")
        {
            Directory.CreateDirectory(original);
            var draft = new TaskDraft(
                name, purpose, new ChosenFolder(original),
                [new ChosenFolder(destination, !Directory.Exists(destination), Places.NewDriveOf(destination) is { } d ? new NewDrive(d.Name, false) : null)])
            {
                KeepDays = keepDays,
            };
            var start = new TaskSetup(Store, Places, Drives, Work, Mover, _engine, Time).Start(draft);
            Assert.True(start.Task is not null, $"{start.Refusal}");
            return new(Store, Places, Work, Mover.SetAside, _engine, Time, Scheduler, start.Task.Id, history: History);
        }

        public IReadOnlyList<StoredTask> Tasks() =>
            [.. Store.GetTasks().Select(t => new StoredTask(Store, Places, Work, Mover.SetAside, _engine, Time, Scheduler, t.Id, history: History))];

        public RestoreSource Checkpoint(string original, string home, int keepDays = 30)
        {
            var task = Start(TaskPurpose.Checkpoint, original, home, keepDays, "Kept " + Path.GetFileName(original));
            Assert.Equal(RunOutcome.Complete, task.RunOne(null, CancellationToken.None).Outcome);
            var saved = task.Checkpoints()[0];
            return new RestoreSource(saved.Folder, saved.Checkpoint, PlaceOf(home));
        }

        public Guid PlaceOf(string folder) => Store.GetPlaces().Single(p => Places.Look(p.Id).Path == folder).Id;

        public IReadOnlyList<CheckpointFile> Files(RestoreSource source) =>
            [.. Restorer.ContentsOf(source, CancellationToken.None)!.Files.OrderBy(f => f.Path, StringComparer.Ordinal)];

        public RestoreResult PutBack(
            RestoreSource source, string original, IReadOnlyList<CheckpointFile>? files = null, CancellationToken cancel = default) =>
            Restorer.PutBack(source, files ?? Files(source), new RestoreTarget(original, PlaceOf(original)), null, cancel);

        public RestoreResult PutBack(RestoreSource source, RestoreTarget target) =>
            Restorer.PutBack(source, Files(source), target, null, CancellationToken.None);

        public void Dispose() => Store.Dispose();
    }
}
