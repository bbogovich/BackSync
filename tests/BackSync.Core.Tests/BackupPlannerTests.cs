namespace BackSync.Core.Tests;

public class BackupPlannerTests
{
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private static FileEntry File(string path, long size = 1, double secondsLater = 0) =>
        new(path, false, size, Noon.AddSeconds(secondsLater));

    private static FileEntry Folder(string path) => new(path, true, 0, default);

    private static ScanResult Scan(params FileEntry[] entries) => new(true, entries, []);

    [Fact]
    public void MissingFilesAreCopiedAndDifferentOnesReplaced()
    {
        var plan = BackupPlanner.Plan(
            Scan(File("new"), File("size", 2), File("time", 1, 10), File("equal")),
            Scan(File("size", 1), File("time"), File("equal")));

        Assert.Equal(
            [(ActionKind.Copy, "new"), (ActionKind.Replace, "size"), (ActionKind.Replace, "time")],
            plan.Actions.Select(a => (a.Kind, a.Path)));
    }

    [Fact]
    public void ATimeWithinTwoSecondsIsTheSame()
    {
        var plan = BackupPlanner.Plan(Scan(File("a", 1, 2), File("b", 1, 2.1)), Scan(File("a"), File("b")));

        Assert.Equal("b", Assert.Single(plan.Actions).Path);
    }

    [Fact]
    public void FoldersComeBeforeWhatIsInThem()
    {
        var plan = BackupPlanner.Plan(Scan(File("a/b/file"), Folder("a/b"), Folder("a")), ScanResult.Absent);

        Assert.Equal(["a", "a/b", "a/b/file"], plan.Actions.Select(a => a.Path));
    }

    [Fact]
    public void UpperAndLowerCaseAreTheSamePath()
    {
        Assert.Empty(BackupPlanner.Plan(Scan(File("Photo.JPG")), Scan(File("photo.jpg"))).Actions);
    }

    private static IEnumerable<(ActionKind, string)> Steps(BackupPlan plan) => plan.Actions.Select(a => (a.Kind, a.Path));

    /// <summary>R-BAK-001.C4: files before the folders they are in, and those from the inside out.</summary>
    [Fact]
    public void WhatTheOriginalLacksIsRemoved()
    {
        var plan = BackupPlanner.Plan(
            Scan(Folder("a"), File("a/new")),
            Scan(Folder("a"), File("a/extra"), Folder("old"), Folder("old/in"), File("old/in/b"), File("c")));

        Assert.Equal(
            [
                (ActionKind.Copy, "a/new"), (ActionKind.RemoveFile, "a/extra"), (ActionKind.RemoveFile, "c"),
                (ActionKind.RemoveFile, "old/in/b"), (ActionKind.RemoveFolder, "old/in"), (ActionKind.RemoveFolder, "old"),
            ],
            Steps(plan));
        Assert.Equal(["a"], plan.FolderTimes.Select(f => f.Path));
    }

    /// <summary>What could not be read in the original may exist there, so nothing at or below it is removed.</summary>
    [Fact]
    public void NothingIsRemovedWhereTheOriginalIsNotKnown()
    {
        var original = new ScanResult(
            true, [Folder("locked")], [new("locked", SkipReason.Unreadable), new("cloud", SkipReason.OnlineOnly)]);

        var plan = BackupPlanner.Plan(original, Scan(Folder("locked"), File("locked/a"), File("cloud"), File("b")));

        Assert.Equal([(ActionKind.RemoveFile, "b")], Steps(plan));
        Assert.Equal(["cloud", "locked"], plan.Skipped.Select(s => s.Path).Order());
    }

    [Fact]
    public void AFolderStaysWhileSomethingInItStays()
    {
        var backup = new ScanResult(
            true, [Folder("a"), Folder("a/b"), File("a/b/x"), Folder("c"), Folder("d")], [new("a/b/link", SkipReason.Link)])
        {
            LeftOut = ["c/Thumbs.db"],
        };

        var plan = BackupPlanner.Plan(Scan(), backup);

        Assert.Equal([(ActionKind.RemoveFile, "a/b/x"), (ActionKind.RemoveFolder, "d")], Steps(plan));
        Assert.Equal(new SkippedPath("a/b/link", SkipReason.Link), Assert.Single(plan.Skipped));
    }

    /// <summary>R-BAK-001.C6: the times of folders that differ, or that the run itself changes.</summary>
    [Fact]
    public void FolderTimesThatDifferAreSet()
    {
        var plan = BackupPlanner.Plan(
            Scan(new("a", true, 0, Noon), new("b", true, 0, Noon), new("c", true, 0, Noon), File("c/new")),
            Scan(new("a", true, 0, Noon.AddHours(1)), new("b", true, 0, Noon.AddSeconds(1)), new("c", true, 0, Noon)));

        Assert.Equal(["c", "a"], plan.FolderTimes.Select(f => f.Path));
    }

    /// <summary>R-BAK-001.C7: files known to have equal contents are kept, and only get the original's time.</summary>
    [Fact]
    public void AFileWithEqualContentsOnlyGetsTheTime()
    {
        var plan = BackupPlanner.Plan(
            Scan(File("a", 1, 60), File("b", 1, 60)), Scan(File("a"), File("b")), new HashSet<string> { "a" });

        Assert.Equal([(ActionKind.SetTime, "a"), (ActionKind.Replace, "b")], Steps(plan));
    }

    [Fact]
    public void NamesThatDifferOnlyInCaseAreSkipped()
    {
        var plan = BackupPlanner.Plan(Scan(File("A"), File("a", 2)), Scan(File("a")));

        Assert.Empty(plan.Actions);
        Assert.Equal([new("A", SkipReason.SameName), new("a", SkipReason.SameName)], plan.Skipped);
    }

    [Fact]
    public void NothingIsPlannedBelowAPathThatCouldNotBeRead()
    {
        var backup = new ScanResult(true, [], [new SkippedPath("locked", SkipReason.Unreadable)]);

        var plan = BackupPlanner.Plan(Scan(Folder("locked"), File("locked/a"), File("b")), backup);

        Assert.Equal("b", Assert.Single(plan.Actions).Path);
        Assert.Equal(["locked", "locked/a"], plan.Skipped.Select(s => s.Path));
    }

    /// <summary>R-BAK-001.C3, C4: what is in the way goes first.</summary>
    [Fact]
    public void AFileAndAFolderOfTheSameNameChangePlaces()
    {
        var plan = BackupPlanner.Plan(
            Scan(File("x"), Folder("y"), File("y/a")),
            Scan(Folder("x"), File("x/in"), File("y")));

        Assert.Equal(
            [
                (ActionKind.RemoveFile, "x/in"), (ActionKind.RemoveFile, "y"), (ActionKind.RemoveFolder, "x"),
                (ActionKind.CreateFolder, "y"), (ActionKind.Copy, "x"), (ActionKind.Copy, "y/a"),
            ],
            Steps(plan));
        Assert.Empty(plan.Skipped);
    }

    [Fact]
    public void AFolderInTheWayStaysWhenSomethingInItStays()
    {
        var backup = Scan(Folder("x"), File("x/in")) with { LeftOut = ["x/Thumbs.db"] };

        var plan = BackupPlanner.Plan(Scan(File("x")), backup);

        Assert.Empty(plan.Actions);
        Assert.Equal(new SkippedPath("x", SkipReason.FileAndFolder), Assert.Single(plan.Skipped));
    }
}
