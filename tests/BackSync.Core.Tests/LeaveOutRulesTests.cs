namespace BackSync.Core.Tests;

/// <summary>R-SCN-001.C3, C8, C10: what a name on the list leaves out, and which names cannot be on it.</summary>
public sealed class LeaveOutRulesTests
{
    private static readonly DateTime Time = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private static FileEntry FileAt(string path, long size = 1) => new(path, false, size, Time, FileAttributes.Normal);

    private static FileEntry FolderAt(string path) => new(path, true, 0, Time, FileAttributes.Directory);

    private static BaselineEntry Known(string path) => new(path, false, 1, Time, 1, Time);

    [Theory]
    [InlineData("*.iso", "windows.iso", true)]
    [InlineData("*.iso", "a/b/WINDOWS.ISO", true)]
    [InlineData("*.iso", "images.iso/readme.txt", true)]
    [InlineData("*.iso", "windows.iso.txt", false)]
    [InlineData("*.iso", "iso", false)]
    [InlineData("Cache", "a/cache/b.txt", true)]
    [InlineData("Cache", "a/cached.txt", false)]
    [InlineData("scan?.pdf", "scan1.pdf", true)]
    [InlineData("scan?.pdf", "scan12.pdf", false)]
    [InlineData("é.txt", "e\u0301.txt", true)]
    public void ANameCountsForFilesAndFoldersAtEveryLevel(string name, string path, bool isLeftOut) =>
        Assert.Equal(isLeftOut, LeaveOutRules.Standard.With(name).LeavesOut(path));

    [Theory]
    [InlineData("", LeaveOutProblem.Empty)]
    [InlineData("   ", LeaveOutProblem.Empty)]
    [InlineData("*", LeaveOutProblem.TooMuch)]
    [InlineData("**", LeaveOutProblem.TooMuch)]
    [InlineData("*.*", LeaveOutProblem.TooMuch)]
    [InlineData("?*", LeaveOutProblem.TooMuch)]
    [InlineData("*e*", LeaveOutProblem.TooMuch)]
    [InlineData("*..*", LeaveOutProblem.TooMuch)]
    [InlineData("Videos/*.iso", LeaveOutProblem.HasFolder)]
    [InlineData(@"C:\Videos", LeaveOutProblem.HasFolder)]
    [InlineData("a:b", LeaveOutProblem.NotAllowed)]
    [InlineData("a|b", LeaveOutProblem.NotAllowed)]
    [InlineData("..", LeaveOutProblem.NotAllowed)]
    [InlineData("*.ISO", LeaveOutProblem.Known)]
    [InlineData("*.c", null)]
    [InlineData("a", null)]
    [InlineData(" node_modules ", null)]
    public void ANameThatWouldLeaveOutEverythingIsRefused(string name, LeaveOutProblem? problem) =>
        Assert.Equal(problem, LeaveOutRules.Standard.With("*.iso").Check(name));

    [Fact]
    public void TheListHasAnEnd()
    {
        var full = new LeaveOutRules(true, [.. Enumerable.Range(0, LeaveOutRules.MostNames).Select(n => $"name {n}")]);
        Assert.Equal(LeaveOutProblem.TooMany, full.Check("one more"));
        Assert.Null(full.Without("NAME 7").Check("one more"));
    }

    /// <summary>What programs make can be kept; BackSync's own files never are.</summary>
    [Fact]
    public void BackSyncsOwnFilesAreAlwaysLeftOut()
    {
        var all = new LeaveOutRules(false, []);
        Assert.All(["~$letter.docx", "a.tmp", "Thumbs.db", "desktop.ini", ".DS_Store", "._a"], n => Assert.False(all.LeavesOut(n)));
        Assert.All(["~$letter.docx", "a.tmp", "Thumbs.db", "desktop.ini", ".DS_Store", "._a"], n => Assert.True(LeaveOutRules.Standard.LeavesOut(n)));
        Assert.All(
            [".backsync/place.json", ".backsync-drive", "BackSync Checkpoints/x", "a.backsync-part", "$Recycle.Bin", "System Volume Information"],
            n => Assert.True(all.LeavesOut(n)));
    }

    [Fact]
    public void TwoListsAreEqualByWhatIsInThem()
    {
        Assert.Equal(new LeaveOutRules(true, ["a", "b"]), new LeaveOutRules(true, ["a", "b"]));
        Assert.NotEqual(new LeaveOutRules(true, ["a", "b"]), new LeaveOutRules(true, ["a"]));
    }

    /// <summary>
    /// R-SCN-001.C7: the list was changed between the two scans, so that only one of them left the file out. Neither
    /// planner takes it for deleted or for new.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatOnlyOneScanLeftOutIsNeverDeleted(bool isInOriginal)
    {
        var left = new ScanResult(true, [FolderAt("old")], []) { LeftOut = ["film.iso", "old/images.iso"] };
        var seen = new ScanResult(true, [FileAt("film.iso"), FolderAt("old"), FolderAt("old/images.iso"), FileAt("old/images.iso/a.txt")], []);
        var (a, b) = isInOriginal ? (left, seen) : (seen, left);

        var backup = BackupPlanner.Plan(a, b);
        Assert.Empty(backup.Actions);
        Assert.Empty(backup.Skipped);

        List<BaselineEntry> known = [Known("film.iso"), Known("old/images.iso/a.txt"), SyncPlanner.FolderEntry("old"), SyncPlanner.FolderEntry("old/images.iso")];
        var plan = SyncPlanner.Plan(a, b, known);
        Assert.Empty(plan.Steps);
        Assert.Empty(plan.Questions);
        Assert.Equal(["film.iso", "old/images.iso", "old/images.iso/a.txt"], plan.Forgotten.Order(StringComparer.Ordinal));
    }

    /// <summary>The folder above is gone from one side, and holds something on the other that is left out.</summary>
    [Fact]
    public void AFolderWithSomethingLeftOutStays()
    {
        var original = new ScanResult(true, [FileAt("a.txt")], []);
        var backup = new ScanResult(true, [FileAt("a.txt"), FolderAt("old")], []) { LeftOut = ["old/film.iso"] };
        Assert.Empty(BackupPlanner.Plan(original, backup).Actions);
        Assert.Empty(SyncPlanner.Plan(original, backup, [Known("a.txt"), SyncPlanner.FolderEntry("old")]).Steps);
    }
}
