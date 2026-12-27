namespace BackSync.Core.Tests;

/// <summary>R-SYN-001: what is planned from two scans and the baseline.</summary>
public class SyncPlannerTests
{
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>The clock of side B is 3 years behind.</summary>
    private static readonly DateTime NoonOnB = Noon.AddYears(-3);

    private static FileEntry File(string path, DateTime time, long size = 10) => new(path, false, size, time);

    private static FileEntry Folder(string path) => new(path, true, 0, Noon);

    private static ScanResult Scan(params FileEntry[] entries) => new(true, entries, []);

    private static BaselineEntry Known(string path) => new(path, false, 10, Noon, 10, NoonOnB);

    private static BaselineEntry KnownFolder(string path) => new(path, true, 0, Noon, 0, Noon);

    private static string Describe(SyncPlan plan) => string.Join(
        "; ",
        [
            .. plan.Steps.Select(s => s.Kind == StepKind.Compare ? $"Compare {s.Path}" : $"{s.Kind} {s.Path} on {s.Target}"),
            .. plan.Agreed.Select(e => $"agree {e.Path}"),
            .. plan.Forgotten.Select(p => $"forget {p}"),
            .. plan.Questions.Select(q => $"{q.Kind} {q.Path}"),
            .. plan.Skipped.Select(s => $"{s.Reason} {s.Path}"),
        ]);

    /// <summary>TC-1 (C2 to C5, C10): the table of the specification. A new file is in no baseline; "same size" needs a look inside.</summary>
    [Theory]
    [InlineData("unchanged", "unchanged", "")]
    [InlineData("changed", "unchanged", "Copy f on B")]
    [InlineData("unchanged", "changed", "Copy f on A")]
    [InlineData("new", "absent", "Copy f on B")]
    [InlineData("absent", "new", "Copy f on A")]
    [InlineData("gone", "unchanged", "RemoveFile f on B")]
    [InlineData("unchanged", "gone", "RemoveFile f on A")]
    [InlineData("changed", "changed", "Compare f")]
    [InlineData("changed", "resized", "TwoVersions f")]
    [InlineData("new", "new", "Compare f")]
    [InlineData("new", "new, other size", "TwoVersions f")]
    [InlineData("gone", "changed", "EditedAndDeleted f")]
    [InlineData("changed", "gone", "EditedAndDeleted f")]
    [InlineData("gone", "gone", "forget f")]
    public void EveryCombinationFollowsTheTable(string a, string b, string expected)
    {
        BaselineEntry[] baseline = a is "new" or "absent" ? [] : [Known("f")];

        Assert.Equal(expected, Describe(SyncPlanner.Plan(On(a, Noon), On(b, NoonOnB), baseline)));

        static ScanResult On(string state, DateTime time) => state switch
        {
            "gone" or "absent" => Scan(),
            "unchanged" => Scan(File("f", time)),
            "resized" or "new, other size" => Scan(File("f", time.AddDays(1), 11)),
            _ => Scan(File("f", time.AddDays(1))),
        };
    }

    /// <summary>TC-2 (C6): a file edited where the clock is 3 years behind is older by its time, and still the new version.</summary>
    [Fact]
    public void AWrongClockDoesNotMatter()
    {
        var plan = SyncPlanner.Plan(Scan(File("f", Noon)), Scan(File("f", NoonOnB.AddHours(1), 12)), [Known("f")]);

        Assert.Equal("Copy f on A", Describe(plan));
    }

    /// <summary>TC-2 (C1): 2 seconds are how coarsely some drives store times; 3 are a change.</summary>
    [Theory]
    [InlineData(2, "")]
    [InlineData(-2, "")]
    [InlineData(3, "Copy f on A")]
    [InlineData(-3, "Copy f on A")]
    public void TwoSecondsAreNoChange(int seconds, string expected) =>
        Assert.Equal(
            expected,
            Describe(SyncPlanner.Plan(Scan(File("f", Noon)), Scan(File("f", NoonOnB.AddSeconds(seconds))), [Known("f")])));

    /// <summary>TC-4 (C8): the folder and its new file stay, so the other side gets both again; the rest is removed.</summary>
    [Fact]
    public void ADeletedFolderWithANewFileStays()
    {
        var b = Scan(Folder("d"), Folder("d/old"), File("d/old/f", NoonOnB), File("d/f", NoonOnB), File("d/new", NoonOnB));

        var plan = SyncPlanner.Plan(Scan(), b, [KnownFolder("d"), KnownFolder("d/old"), Known("d/old/f"), Known("d/f")]);

        Assert.Equal(
            "CreateFolder d on A; Copy d/new on A; RemoveFile d/f on B; RemoveFile d/old/f on B; RemoveFolder d/old on B",
            Describe(plan));
    }

    [Fact]
    public void ADeletedFolderIsRemovedAfterWhatIsInIt()
    {
        var a = Scan(Folder("d"), Folder("d/e"), File("d/e/f", Noon));

        var plan = SyncPlanner.Plan(a, Scan(), [KnownFolder("d"), KnownFolder("d/e"), Known("d/e/f")]);

        Assert.Equal("RemoveFile d/e/f on A; RemoveFolder d/e on A; RemoveFolder d on A", Describe(plan));
    }

    /// <summary>C8: a file in question, a skipped one and one that is left out stay, and their folder with them.</summary>
    [Fact]
    public void AFolderStaysWithWhatStaysInIt()
    {
        BaselineEntry[] baseline = [KnownFolder("d"), Known("d/f")];

        Assert.Equal(
            "EditedAndDeleted d/f",
            Describe(SyncPlanner.Plan(Scan(), Scan(Folder("d"), File("d/f", NoonOnB.AddDays(1))), baseline)));
        Assert.Equal(
            "RemoveFile d/f on B; Link d/link",
            Describe(SyncPlanner.Plan(
                Scan(), Scan(Folder("d"), File("d/f", NoonOnB)) with { Skipped = [new("d/link", SkipReason.Link)] }, baseline)));
        Assert.Equal(
            "RemoveFile d/f on B",
            Describe(SyncPlanner.Plan(Scan(), Scan(Folder("d"), File("d/f", NoonOnB)) with { LeftOut = ["d/Thumbs.db"] }, baseline)));
    }

    /// <summary>TC-4 (C7), on either side, and with what is in the folder.</summary>
    [Fact]
    public void AFileThatBecameAFolderIsAQuestion()
    {
        var file = Scan(File("x", Noon));
        var folder = Scan(Folder("x"), File("x/f", Noon));

        Assert.Equal("TwoVersions x", Describe(SyncPlanner.Plan(folder, Scan(File("x", NoonOnB)), [Known("x")])));
        Assert.Equal("TwoVersions x", Describe(SyncPlanner.Plan(file, folder, [Known("x")])));
        Assert.Equal("TwoVersions x", Describe(SyncPlanner.Plan(file, folder, [KnownFolder("x"), Known("x/f")])));
        Assert.Equal("EditedAndDeleted x", Describe(SyncPlanner.Plan(folder, Scan(), [Known("x")])));
        Assert.Equal("EditedAndDeleted x", Describe(SyncPlanner.Plan(Scan(), file, [KnownFolder("x"), Known("x/f")])));
    }

    /// <summary>TC-4 (C9): two names that differ only in case, as files or as folders with files.</summary>
    [Fact]
    public void NamesThatDifferOnlyInCaseAreSkippedOnOneSideAndTheSameOnTwo()
    {
        var two = Scan(File("Notes.txt", Noon.AddDays(1)), File("notes.txt", Noon.AddDays(2)));
        Assert.Equal("SameName Notes.txt; SameName notes.txt", Describe(SyncPlanner.Plan(two, Scan(File("notes.txt", NoonOnB)), [Known("notes.txt")])));
        Assert.Equal("SameName Notes.txt; SameName notes.txt", Describe(SyncPlanner.Plan(two, Scan(), [Known("notes.txt")])));

        var folders = Scan(Folder("D"), Folder("d"), File("D/f", Noon), File("d/f", Noon), File("d/g", Noon));
        Assert.Equal("SameName D; SameName d", Describe(SyncPlanner.Plan(folders, Scan(), [])));

        Assert.Equal("", Describe(SyncPlanner.Plan(Scan(File("Notes.txt", Noon)), Scan(File("notes.TXT", NoonOnB)), [Known("NOTES.txt")])));
    }

    /// <summary>R-SCN-001.C2, C5, C7 and V1: what a side does not know is never taken for deleted.</summary>
    [Fact]
    public void WhatASideDoesNotKnowIsNotDeleted()
    {
        BaselineEntry[] baseline = [KnownFolder("d"), Known("d/f"), Known("g")];
        var all = Scan(Folder("d"), File("d/f", Noon), File("g", Noon));
        var unknown = Scan(Folder("d")) with { Skipped = [new("d", SkipReason.Unreadable), new("g", SkipReason.OnlineOnly)] };

        Assert.Equal("Unreadable d; OnlineOnly g", Describe(SyncPlanner.Plan(all, unknown, baseline)));
        Assert.Equal("Unreadable d; OnlineOnly g", Describe(SyncPlanner.Plan(Scan(), unknown, baseline)));
    }

    /// <summary>ADR-3.C1: without a baseline nothing is removed.</summary>
    [Fact]
    public void WithoutABaselineNothingIsRemoved()
    {
        var plan = SyncPlanner.Plan(
            Scan(Folder("d"), File("d/f", Noon), File("same", Noon)), Scan(Folder("D"), Folder("e"), File("same", NoonOnB)), []);

        Assert.Equal("CreateFolder e on A; Compare same; Copy d/f on B; agree d", Describe(plan));
    }

    /// <summary>
    /// R-SYN-003.C5: when a run ended after the earlier version was set aside and before the new one had its name, the
    /// file is missing because of BackSync, not because someone deleted it.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)] // edited since the baseline
    public void AFileMissingBesideItsLeftoverWasNotDeleted(int days)
    {
        var plan = SyncPlanner.Plan(
            Scan(File("f", Noon.AddDays(days))), Scan() with { Leftovers = ["F.backsync-part"] }, [Known("f")]);

        Assert.Equal("Copy f on B; forget f", Describe(plan));
    }

    /// <summary>R-RST-002.C7: a path that the user brought back is new on the side that lacks it, and agreed once both have it.</summary>
    [Fact]
    public void WhatWasBroughtBackIsNotDeletedAgain()
    {
        BaselineEntry[] baseline =
            [KnownFolder("d") with { BroughtBack = Side.A }, Known("d/f") with { BroughtBack = Side.A }, Known("g")];
        var there = Scan(Folder("d"), File("d/f", Noon), File("g", Noon));

        Assert.Equal("CreateFolder d on B; Copy d/f on B; RemoveFile g on A; forget d; forget d/f",
            Describe(SyncPlanner.Plan(there, Scan(), baseline)));

        var both = SyncPlanner.Plan(there, Scan(Folder("d"), File("d/f", NoonOnB), File("g", NoonOnB)), baseline);
        Assert.Equal("agree d; agree d/f", Describe(both));
        Assert.All(both.Agreed, e => Assert.Null(e.BroughtBack));

        // it is gone from the side it was brought back to: the user deleted it again
        Assert.Equal("RemoveFile f on B", Describe(SyncPlanner.Plan(
            Scan(), Scan(File("f", NoonOnB)), [Known("f") with { BroughtBack = Side.A }])));
    }
}
