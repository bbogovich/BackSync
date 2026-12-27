using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>What the tasks make of files that were put back, other drives, and "Recently removed" (R-RST-002.C5 to C7).</summary>
public sealed partial class StoredTaskTests
{
    private string Nas => Path.Combine(Folder, "Nas");

    /// <summary>TC-3, C7.</summary>
    [Fact]
    public void ADeletedFileThatIsBackIsCopiedToTheOtherSide()
    {
        using var world = new World(Folder);
        Put("d/a.txt", "a");
        Put("keep.txt", "k");
        var source = world.Checkpoint(Original, Archive);
        var same = world.Start(TaskPurpose.Same, Original, Nas);
        Run(same);
        Directory.Delete(Path.Combine(Original, "d"), true);
        Run(same);
        Assert.Equal(["keep.txt: k"], Tree(Nas));

        world.PutBack(source, Original);

        Assert.Equal(["Nas"], world.Restorer.AlsoIn(new RestoreTarget(Original, world.PlaceOf(Original))));
        Run(same);
        Assert.Equal(["d", "d/a.txt: a", "keep.txt: k"], Tree(Nas));
        Assert.Equal(Tree(Nas), Tree(Original));
        Assert.Equal(0, Run(same).Copied);
    }

    /// <summary>C7: the deletion on the other side came first, and no run has seen it yet; the file is new all the same.</summary>
    [Fact]
    public void AFileThatIsBackIsNotRemovedForAnEarlierDeletionOnTheOtherSide()
    {
        using var world = new World(Folder);
        Put("d/a.txt", "a");
        Put("keep.txt", "k");
        var source = world.Checkpoint(Original, Archive);
        var same = world.Start(TaskPurpose.Same, Original, Nas);
        Run(same);
        Directory.Delete(Path.Combine(Nas, "d"), true);
        Directory.Delete(Path.Combine(Original, "d"), true);

        world.PutBack(source, Original);
        Run(same);

        Assert.Equal(["d", "d/a.txt: a", "keep.txt: k"], Tree(Nas));
        Assert.Equal(Tree(Nas), Tree(Original));

        // it was a new change once, not for ever
        Directory.Delete(Path.Combine(Nas, "d"), true);
        Run(same);
        Assert.Equal(["keep.txt: k"], Tree(Original));
    }

    /// <summary>C7: size and time are those of the last run, and only the contents differ.</summary>
    [Theory]
    [InlineData(TaskPurpose.Same)]
    [InlineData(TaskPurpose.Backup)]
    public void AVersionWithTheSizeAndTimeOfTheLastRunIsStillAChange(TaskPurpose purpose)
    {
        using var world = new World(Folder);
        var time = new DateTime(2026, 5, 4, 10, 0, 0, DateTimeKind.Utc);
        Put("a.txt", "old");
        File.SetLastWriteTimeUtc(Path.Combine(Original, "a.txt"), time);
        var source = world.Checkpoint(Original, Archive);
        Put("a.txt", "new");
        File.SetLastWriteTimeUtc(Path.Combine(Original, "a.txt"), time);
        var task = world.Start(purpose, Original, Nas);
        Run(task);
        Assert.Equal(["a.txt: new"], Tree(Nas));

        world.PutBack(source, Original);
        Run(task);

        Assert.Equal(["a.txt: old"], Tree(Nas));
        Assert.Equal(["a.txt: old"], Tree(Original));
        Assert.Empty(world.Store.GetQuestions());
        Assert.Equal(0, Run(task).Copied);
    }

    [Fact]
    public void ABackupCarriesOnWhatIsBack()
    {
        using var world = new World(Folder);
        Put("a.txt", "old");
        Put("b.txt", "gone");
        var source = world.Checkpoint(Original, Archive);
        var backup = world.Start(TaskPurpose.Backup, Original, Nas);
        Put("a.txt", "the new one");
        File.Delete(Path.Combine(Original, "b.txt"));
        Run(backup);

        world.PutBack(source, Original);
        Run(backup);

        Assert.Equal(["a.txt: old", "b.txt: gone"], Tree(Nas));
    }

    /// <summary>C7 with R-SAF-002: replacing many files may be asked about; it is said beforehand, and nothing is undone by itself.</summary>
    [Fact]
    public void ManyReplacedFilesMayBeAskedAboutAndStayBack()
    {
        using var world = new World(Folder);
        Fill("old");
        var source = world.Checkpoint(Original, Archive);
        Fill("the new one");
        var same = world.Start(TaskPurpose.Same, Original, Nas);
        Run(same);

        var done = world.PutBack(source, Original);

        Assert.Equal(["Docs"], done.MayAsk);
        var held = same.RunOne(null, CancellationToken.None);
        Assert.Equal(RunOutcome.Held, held.Outcome);
        Assert.All(Tree(Original), f => Assert.EndsWith(": old", f, StringComparison.Ordinal));
        same.Agree(same.Task.Links[0].Id, same.Facts(look: false)[0].Large!);
        Run(same);
        Assert.Equal(Tree(Original), Tree(Nas));
    }

    /// <summary>C7 with R-SAF-002.C8: bringing back what was deleted answers the question about the deletions.</summary>
    [Fact]
    public void DeletedFilesThatAreBackEndTheQuestionAboutThem()
    {
        using var world = new World(Folder);
        Fill("old");
        var source = world.Checkpoint(Original, Archive);
        var same = world.Start(TaskPurpose.Same, Original, Nas);
        Run(same);
        foreach (var file in Directory.GetFiles(Original, "*.txt"))
        {
            File.Delete(file);
        }

        Assert.Equal(RunOutcome.Held, same.RunOne(null, CancellationToken.None).Outcome);

        var done = world.PutBack(source, Original);

        Assert.Empty(done.MayAsk);
        Run(same);
        Assert.Equal((30, 30), (Tree(Original).Count, Tree(Nas).Count));
        Assert.False(same.Facts(look: true)[0].IsLargeHeld);
    }

    /// <summary>C7 for undoing: the version that is there again is carried on as well.</summary>
    [Fact]
    public void UndoingIsAChangeForTheTasksToo()
    {
        using var world = new World(Folder);
        Put("a.txt", "old");
        Put("b.txt", "b");
        var source = world.Checkpoint(Original, Archive);
        Put("a.txt", "the new one");
        File.Delete(Path.Combine(Original, "b.txt"));
        var same = world.Start(TaskPurpose.Same, Original, Nas);
        Run(same);
        var done = world.PutBack(source, Original);
        Run(same);
        Assert.Equal(["a.txt: old", "b.txt: b"], Tree(Nas));

        world.Restorer.Undo(done, CancellationToken.None);
        Run(same);

        Assert.Equal(["a.txt: the new one"], Tree(Original));
        Assert.Equal(["a.txt: the new one"], Tree(Nas));
    }

    /// <summary>A backup removes what its original does not have, so nothing is put there.</summary>
    [Fact]
    public void NothingIsPutIntoABackupOrTheCopyItself()
    {
        using var world = new World(Folder);
        Put("a.txt", "a");
        var source = world.Checkpoint(Original, Archive);
        Run(world.Start(TaskPurpose.Backup, Original, Nas));
        Directory.CreateDirectory(Path.Combine(Nas, "in"));
        var before = Tree(Folder, all: true);

        foreach (var folder in (string[])[Nas, Path.Combine(Nas, "in"), Path.Combine(Archive, "BackSync Checkpoints")])
        {
            Assert.Equal(RestoreOutcome.TargetRefused, world.PutBack(source, new RestoreTarget(folder)).Outcome);
        }

        Assert.Equal(before, Tree(Folder, all: true));
    }

    /// <summary>TC-2, C5: a computer that knows nothing of the drive only reads it.</summary>
    [Fact]
    public void AnUnknownDriveIsReadAndNotTouched()
    {
        var drive = Path.Combine(Folder, "Drive");
        Directory.CreateDirectory(drive);
        using (var first = new World(Folder))
        {
            Put("a.txt", "a");
            Put("sub/b.txt", "b");
            first.Checkpoint(Original, Path.Combine(drive, "Kept"));
            Run(first.Start(TaskPurpose.Backup, Original, Path.Combine(drive, "Live")));
        }

        PutIn(Path.Combine(drive, "Kept", "BackSync Checkpoints", "Unfinished"), "x.txt", "x");
        var before = Tree(drive, all: true);
        using var world = new World(Folder, data: "data2");

        var found = FileRestorer.LookOn(drive, CancellationToken.None);

        Assert.Equal(2, found.Count);
        var live = Assert.Single(found, f => f.Checkpoint is null);
        var saved = Assert.Single(found, f => f.Checkpoint is not null);
        Assert.All(world.Files(live), f => Assert.Equal("", f.Hash));
        Assert.All(world.Files(saved), f => Assert.NotEqual("", f.Hash));
        foreach (var (source, name) in ((RestoreSource, string)[])[(live, "One"), (saved, "Two")])
        {
            var target = Path.Combine(Folder, name);
            Directory.CreateDirectory(target);
            Assert.Equal(2, world.PutBack(source, new RestoreTarget(target)).Restored.Count);
            Assert.Equal(["a.txt: a", "sub", "sub/b.txt: b"], Tree(target, all: true));
        }

        Assert.Equal(before, Tree(drive, all: true));
        Assert.Empty(world.Store.GetPlaces());
        Assert.Empty(world.Store.GetTasks());

        // another drive has its letter now
        var elsewhere = live with { MarkerId = Guid.NewGuid() };
        Assert.Equal(RestoreOutcome.SourceAway, world.Restorer.PutBack(
            elsewhere, world.Files(live), new RestoreTarget(Path.Combine(Folder, "One")), null, CancellationToken.None).Outcome);
    }

    /// <summary>TC-2, C6.</summary>
    [Fact]
    public void RecentlyRemovedIsOneListOfAllPresentPlacesNewestFirst()
    {
        var time = new Clock();
        using var world = new World(Folder, time: time);
        Put("a.txt", "a");
        Put("b.txt", "b");
        Put("c.txt", "c");
        var same = world.Start(TaskPurpose.Same, Original, Nas, keepDays: 60);
        Run(same);
        File.Delete(Path.Combine(Original, "a.txt"));
        Run(same); // set aside on the NAS
        time.Now += TimeSpan.FromDays(10);
        File.Delete(Path.Combine(Nas, "b.txt"));
        Run(same); // set aside in the original

        var list = world.Restorer.Removed();

        Assert.Equal(
            [("b.txt", "Original", 60), ("a.txt", "Nas", 50)],
            list.Select(r => (r.File.Path, Path.GetFileName(r.Root), r.DaysLeft)));

        world.Store.SaveTask(world.Store.GetTasks()[0] with { KeepDays = 20 });
        Assert.Equal([20, 10], world.Restorer.Removed().Select(r => r.DaysLeft));

        Put("b.txt", "another");
        var done = world.Restorer.BringBack(list[0], CancellationToken.None);
        Assert.NotNull(Assert.Single(done.Restored).Aside);
        Assert.Equal(["b.txt: b", "c.txt: c"], Tree(Original));
        world.Restorer.Undo(done, CancellationToken.None);
        Assert.Equal(["b.txt: another", "c.txt: c"], Tree(Original));

        world.Restorer.BringBack(world.Restorer.Removed().Single(r => r.File.Path == "a.txt"), CancellationToken.None);
        Run(same);
        Assert.Contains("a.txt: a", Tree(Original)); // it is new there, not deleted here

        Directory.Move(Nas, Nas + " away");
        Assert.All(world.Restorer.Removed(), r => Assert.Equal(Original, r.Root));
    }

    /// <summary>C6, C7: the next run would remove it from the backup again, so it goes to the original.</summary>
    [Fact]
    public void WhatABackupSetAsideGoesBackToTheOriginal()
    {
        using var world = new World(Folder);
        Put("sub/a.txt", "a");
        Put("b.txt", "b");
        var backup = world.Start(TaskPurpose.Backup, Original, Nas);
        Run(backup);
        Directory.Delete(Path.Combine(Original, "sub"), true);
        Run(backup);

        var done = world.Restorer.BringBack(Assert.Single(world.Restorer.Removed()), CancellationToken.None);

        Assert.Equal(RestoreOutcome.Done, done.Outcome);
        Assert.Equal(["b.txt: b", "sub", "sub/a.txt: a"], Tree(Original));
        Run(backup);
        Assert.Equal(Tree(Original), Tree(Nas));
    }

    [Fact]
    public void WhatWasBroughtBackIsRememberedWithTheBaseline()
    {
        using var world = new World(Folder);
        var link = world.Start(TaskPurpose.Same, Original, Nas).Task.Links[0].Id;
        var now = new DateTime(2026, 5, 4, 10, 0, 0, DateTimeKind.Utc);
        BaselineEntry[] entries =
            [new("a", false, 1, now, 1, now, "AB") { BroughtBack = Side.B }, new("b", false, -1, now, 1, now)];

        world.Store.SaveBaseline(link, entries);

        Assert.Equal(entries, world.Store.GetBaseline(link).OrderBy(e => e.Path));
    }

    private void Fill(string text)
    {
        foreach (var n in Enumerable.Range(0, 30))
        {
            Put($"{n:00}.txt", text);
        }
    }

    private static RunResult Run(StoredTask task)
    {
        var result = task.RunOne(null, CancellationToken.None);
        Assert.Equal(RunOutcome.Complete, result.Outcome);
        return result;
    }
}
