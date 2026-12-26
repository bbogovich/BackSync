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

    [Fact]
    public void ExtraFilesInTheBackupAreLeftAloneForNow()
    {
        Assert.Empty(BackupPlanner.Plan(Scan(), Scan(File("extra"))).Actions);
    }

    [Fact]
    public void NothingIsPlannedBelowAPathThatCouldNotBeRead()
    {
        var backup = new ScanResult(true, [], [new SkippedPath("locked", SkipReason.Unreadable)]);

        var plan = BackupPlanner.Plan(Scan(Folder("locked"), File("locked/a"), File("b")), backup);

        Assert.Equal("b", Assert.Single(plan.Actions).Path);
        Assert.Equal(["locked", "locked/a"], plan.Skipped.Select(s => s.Path));
    }

    [Fact]
    public void AFileAndAFolderOfTheSameNameAreSkipped()
    {
        var plan = BackupPlanner.Plan(
            Scan(File("x"), Folder("y"), File("y/a")),
            Scan(Folder("x"), File("y")));

        Assert.Empty(plan.Actions);
        Assert.Equal(["x", "y", "y/a"], plan.Skipped.Select(s => s.Path).Order());
    }
}
