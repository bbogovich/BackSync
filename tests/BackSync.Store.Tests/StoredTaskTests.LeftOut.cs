using BackSync.Core;

namespace BackSync.Store.Tests;

/// <summary>R-SCN-001.C7, C11: names that are left out from now on, and names that come back, with real folders.</summary>
public sealed partial class StoredTaskTests
{
    private static void LeaveOut(IStore store, params string[] names) =>
        store.ChangeSettings(s => s with { LeaveOut = new(s.LeaveOut.Temporary, names) });

    /// <summary>The copies on the drive stay as they are, whatever becomes of the original, and nothing is asked.</summary>
    [Fact]
    public void ABackupKeepsTheCopiesOfWhatIsLeftOutFromNowOn()
    {
        using var store = Open();
        var mover = new FileMover();
        var backup = Create(store, Original, Backup, mover: mover);
        Write("a.txt", "a");
        Write("film.iso", "film");
        Write("old/disk.ISO", "disk");
        Write("images.iso/one.txt", "one");
        _ = Run(backup);
        var before = Contents(Backup);

        LeaveOut(store, "*.iso");
        File.WriteAllText(Path.Combine(Original, "film.iso"), "a newer film");
        Directory.Delete(Path.Combine(Original, "old"), true);
        Directory.Delete(Path.Combine(Original, "images.iso"), true);
        Write("new.iso", "new");
        var result = Run(backup);

        Assert.Equal((0, 0, 0), (result.Copied, result.Replaced, result.Removed));
        Assert.Empty(result.Skipped);
        Assert.Equal(before, Contents(Backup));
        Assert.Empty(mover.SetAside.List(Backup));
        Assert.Empty(backup.Facts(look: false)[0].Large?.Files ?? []);

        // The name is taken off the list. What was deleted meanwhile is removed like any other file, and set aside.
        LeaveOut(store);
        _ = Run(backup);
        Assert.Equal(["a.txt: a", "film.iso: a newer film", "new.iso: new"], Contents(Backup));
        Assert.Equal(["film.iso", "images.iso/one.txt", "old/disk.ISO"], mover.SetAside.List(Backup).Select(f => f.Path).Order(StringComparer.Ordinal));
    }

    /// <summary>Thirty files that come back unchanged are neither copied again nor asked about.</summary>
    [Theory]
    [InlineData(TaskPurpose.Backup)]
    [InlineData(TaskPurpose.Same)]
    public void WhatComesBackUnchangedIsLeftAlone(TaskPurpose purpose)
    {
        using var store = Open();
        var task = Create(store, Original, Backup, purpose: purpose);
        Write("a.txt", "a");
        foreach (var n in Enumerable.Range(0, 30))
        {
            Write($"{n:00}.iso", $"{n}");
        }

        _ = Run(task);
        var before = Contents(Backup);
        LeaveOut(store, "*.iso");
        _ = Run(task);
        LeaveOut(store);

        var back = Run(task);
        Assert.Equal((0, 0, 0), (back.Copied, back.Replaced, back.Removed));
        Assert.Empty(back.Large);
        Assert.Equal((before, before), (Contents(Original), Contents(Backup)), new Same());
        Assert.Equal(0, Run(task).Copied);
    }

    /// <summary>
    /// Nothing left out is taken for deleted, on either side. What comes back has no past: the file of one side goes
    /// to the other, and of two versions the user chooses.
    /// </summary>
    [Fact]
    public void ASyncForgetsWhatIsLeftOut()
    {
        using var store = Open();
        var task = TwoWay(store);
        foreach (var name in new[] { "a.txt", "changed.iso", "gone.iso", "same.iso" })
        {
            Write(name, "1", null);
        }

        _ = Run(task);
        LeaveOut(store, "*.iso");
        File.Delete(Path.Combine(Original, "gone.iso"));
        Write("changed.iso", "a newer one", null);
        var left = Run(task);
        Assert.Equal((0, 0, 0), (left.Copied, left.Replaced, left.Removed));
        Assert.Equal(["a.txt: 1", "changed.iso: a newer one", "same.iso: 1"], Contents(Original));
        Assert.Equal(["a.txt: 1", "changed.iso: 1", "gone.iso: 1", "same.iso: 1"], Contents(Backup));

        LeaveOut(store);
        Assert.Equal(RunOutcome.CompleteWithSkips, task.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(["a.txt: 1", "changed.iso: a newer one", "gone.iso: 1", "same.iso: 1"], Contents(Original));
        Assert.Equal(["a.txt: 1", "changed.iso: 1", "gone.iso: 1", "same.iso: 1"], Contents(Backup));
        var question = Assert.Single(store.GetQuestions());
        Assert.Equal(("changed.iso", QuestionKind.TwoVersions), (question.Asked.Path, question.Asked.Kind));

        // It is left out once more, with the question open: the question goes, both versions stay.
        LeaveOut(store, "*.iso");
        _ = Run(task);
        Assert.Empty(store.GetQuestions());
        Assert.Equal("changed.iso: 1", Contents(Backup)[1]);
    }

    /// <summary>R-SAF-002: copies that are left out do not make a deletion of nearly all other files look small.</summary>
    [Fact]
    public void WhatIsLeftOutDoesNotCountForALargeChange()
    {
        using var store = Open();
        var backup = Create(store, Original, Backup);
        foreach (var n in Enumerable.Range(0, 40))
        {
            Write($"{n:00}.txt", $"{n}");
        }

        foreach (var n in Enumerable.Range(0, 100))
        {
            Write($"{n:000}.iso", $"{n}");
        }

        _ = Run(backup);
        LeaveOut(store, "*.iso");
        foreach (var n in Enumerable.Range(0, 30))
        {
            File.Delete(Path.Combine(Original, $"{n:00}.txt"));
        }

        Assert.Equal(RunOutcome.Held, backup.RunOne(null, CancellationToken.None).Outcome);
        Assert.Equal(140, Contents(Backup).Count);
    }

    /// <summary>R-RST-001: a file that is there and left out is not known. It was not deleted.</summary>
    [Fact]
    public void AComparisonDoesNotCallWhatIsLeftOutDeleted()
    {
        using var store = Open();
        var task = Create(store, Original, Backup, purpose: TaskPurpose.Checkpoint);
        Write("a.txt", "a");
        Write("film.iso", "film");
        _ = Run(task);
        LeaveOut(store, "*.iso");
        var first = Assert.Single(task.Checkpoints());

        var compared = task.Compare(first, null, null, CancellationToken.None);
        Assert.Equal(
            [("a.txt", FileChange.Same), ("film.iso", FileChange.Unknown)],
            compared.Files.Select(f => (f.Then.Path, f.Change)));

        // The next checkpoint is without it, and the first keeps it.
        Write("b.txt", "b");
        _ = Run(task);
        Assert.Equal(2, task.Checkpoints().Count);
        Assert.Single(Directory.GetFiles(Backup, "film.iso", SearchOption.AllDirectories));
    }

    /// <summary>What programs make for themselves is copied once the user wants that.</summary>
    [Fact]
    public void TemporaryFilesAreCopiedWhenTheUserWantsThem()
    {
        using var store = Open();
        var backup = Create(store, Original, Backup);
        Write("Thumbs.db", "t");
        Assert.Equal(0, Run(backup).Copied);
        store.ChangeSettings(s => s with { LeaveOut = s.LeaveOut with { Temporary = false } });
        Assert.Equal(1, Run(backup).Copied);
        File.Delete(Path.Combine(Original, "Thumbs.db"));
        store.ChangeSettings(s => s with { LeaveOut = LeaveOutRules.Standard });
        Assert.Equal(0, Run(backup).Removed);
        Assert.Equal(["Thumbs.db: t"], Contents(Backup));
    }

    /// <summary>R-RUN-003.C1: the preview leaves out what the run leaves out, in both directions of the change.</summary>
    [Theory]
    [InlineData(TaskPurpose.Backup)]
    [InlineData(TaskPurpose.Same)]
    public void APreviewFollowsTheList(TaskPurpose purpose)
    {
        using var store = Open();
        var task = Create(store, Original, Backup, purpose: purpose);
        Write("a.txt", "a");
        Write("film.iso", "film");
        _ = Run(task);
        LeaveOut(store, "*.iso");
        File.Delete(Path.Combine(Original, "film.iso"));
        Assert.Empty(Preview().Steps);
        _ = Run(task);

        LeaveOut(store);
        var step = Assert.Single(Preview().Steps);
        Assert.Equal("film.iso", step.Path);
        var run = Run(task);
        Assert.Equal(purpose == TaskPurpose.Backup ? (0, 1) : (1, 0), (run.Copied, run.Removed)); // a sync has forgotten it

        RunPreview Preview() => Assert.Single(task.Preview(null, null, CancellationToken.None)).Result!;
    }

    private sealed class Same : IEqualityComparer<(List<string>, List<string>)>
    {
        public bool Equals((List<string>, List<string>) x, (List<string>, List<string>) y) =>
            x.Item1.SequenceEqual(y.Item1) && x.Item2.SequenceEqual(y.Item2);

        public int GetHashCode((List<string>, List<string>) obj) => obj.Item1.Count;
    }

    /// <summary>R-HLT-003.C3: the copy of a file that is left out is still checked, but whoever deletes it does no damage.</summary>
    [Fact]
    public void ADriveCheckMissesNothingThatIsLeftOut()
    {
        var (partitions, home) = Drives();
        var rules = LeaveOutRules.Standard;
        using var world = new World(Folder, partitions: partitions, scanner: new FolderScanner(new FolderLister(), () => rules));
        Put("a.txt", "alpha");
        Put("one.iso", "one");
        Put("two.iso", "two");
        var docs = Path.Combine(home, "Docs");
        world.Start(TaskPurpose.Backup, Original, docs).RunOne(null, CancellationToken.None);
        rules = rules.With("*.iso");
        File.Delete(Path.Combine(docs, "one.iso"));
        Spoil(Path.Combine(docs, "two.iso"), "twX");

        Assert.Equal((CheckOutcome.Complete, 1), Check(world));

        Assert.Equal(["two.iso Different"], Found(world));
    }
}
