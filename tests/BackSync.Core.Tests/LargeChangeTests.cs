namespace BackSync.Core.Tests;

/// <summary>Unusually large changes wait for the user (R-SAF-002), in a backup and in both directions of a two-way sync.</summary>
public sealed class LargeChangeTests : IDisposable
{
    /// <summary>The kind of run, and the side on which the change arises.</summary>
    public enum Way
    {
        Backup,
        SyncFromA,
        SyncFromB,
    }

    private const string A = "laptop:";
    private const string B = "drive:";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Photos", Noon, 0);

    private readonly Guid _link = Guid.NewGuid();
    private readonly MemoryPlaces _places = new();
    private readonly MemoryStore _store = new();
    private readonly FakeTime _time = new(Noon);
    private DriveRoom? _room;

    public LargeChangeTests() => _ = _places[B];

    public void Dispose() => _store.Dispose();

    /// <summary>R-SAF-002.TC-1 (C1, C2): both limits must be reached, and an empty side is always held.</summary>
    [Theory]
    [InlineData(Way.Backup, 100, 24, false)]
    [InlineData(Way.Backup, 100, 25, true)]
    [InlineData(Way.Backup, 40, 19, false)]
    [InlineData(Way.Backup, 40, 20, true)]
    [InlineData(Way.Backup, 200, 49, false)]
    [InlineData(Way.Backup, 5, 5, true)]
    [InlineData(Way.Backup, 5, 4, false)]
    [InlineData(Way.Backup, 1, 1, true)]
    [InlineData(Way.SyncFromA, 100, 24, false)]
    [InlineData(Way.SyncFromA, 100, 25, true)]
    [InlineData(Way.SyncFromA, 40, 19, false)]
    [InlineData(Way.SyncFromA, 40, 20, true)]
    [InlineData(Way.SyncFromA, 5, 5, true)]
    [InlineData(Way.SyncFromA, 1, 1, true)]
    [InlineData(Way.SyncFromB, 100, 24, false)]
    [InlineData(Way.SyncFromB, 100, 25, true)]
    [InlineData(Way.SyncFromB, 40, 19, false)]
    [InlineData(Way.SyncFromB, 40, 20, true)]
    [InlineData(Way.SyncFromB, 5, 5, true)]
    [InlineData(Way.SyncFromB, 1, 1, true)]
    public void RemovalsAreHeldFromBothLimitsOn(Way way, int files, int gone, bool isHeld)
    {
        Fill(way, files);
        Remove(way, 0, gone);
        var before = Describe();

        var result = Run(way);

        Assert.Equal(isHeld ? RunOutcome.Held : RunOutcome.Complete, result.Outcome);
        Assert.Equal(isHeld ? 0 : gone, result.Removed);
        if (isHeld)
        {
            Assert.Equal(before, Describe()); // C4
            var large = Assert.Single(result.Large);
            Assert.Equal((Arose(way), gone, 0, files, 0, gone == files),
                (large.Arose, large.Gone, large.Changed, large.Known, large.Earlier, large.IsEmpty));
        }
        else
        {
            Assert.Empty(result.Large);
        }
    }

    /// <summary>C1: files that are replaced count like those that are removed, also mixed.</summary>
    [Theory]
    [InlineData(Way.Backup, 24, 0, false)]
    [InlineData(Way.Backup, 25, 0, true)]
    [InlineData(Way.Backup, 13, 12, true)]
    [InlineData(Way.SyncFromA, 24, 0, false)]
    [InlineData(Way.SyncFromA, 25, 0, true)]
    [InlineData(Way.SyncFromA, 13, 12, true)]
    [InlineData(Way.SyncFromB, 24, 0, false)]
    [InlineData(Way.SyncFromB, 25, 0, true)]
    [InlineData(Way.SyncFromB, 13, 12, true)]
    public void ReplacedFilesCountToo(Way way, int changed, int gone, bool isHeld)
    {
        Fill(way, 100);
        Change(way, 0, changed, "locked!");
        Remove(way, 50, gone);
        var before = Describe();

        var result = Run(way);

        Assert.Equal(isHeld ? RunOutcome.Held : RunOutcome.Complete, result.Outcome);
        Assert.Equal((isHeld ? 0 : changed, isHeld ? 0 : gone), (result.Replaced, result.Removed));
        if (isHeld)
        {
            Assert.Equal(before, Describe());
            Assert.Equal((changed, gone), (Assert.Single(result.Large).Changed, result.Large[0].Gone));
        }
    }

    /// <summary>TC-1 (C3): five of 100 files are replaced every five minutes. The run that reaches 25 is held.</summary>
    [Theory]
    [InlineData(Way.Backup)]
    [InlineData(Way.SyncFromA)]
    [InlineData(Way.SyncFromB)]
    public void RunsOfTheLastHourAreAddedUp(Way way)
    {
        Fill(way, 100);
        for (var run = 0; run < 4; run++)
        {
            Change(way, run * 5, 5, "locked!");
            Assert.Equal(RunOutcome.Complete, Run(way).Outcome);
            _time.Advance(TimeSpan.FromMinutes(5));
        }

        Change(way, 20, 5, "locked!");
        var result = Run(way);

        Assert.Equal(RunOutcome.Held, result.Outcome);
        Assert.Equal((5, 20), (Assert.Single(result.Large).Changed, result.Large[0].Earlier));
    }

    /// <summary>V1: deleting 500 files one by one within an hour is held after a part of them.</summary>
    [Theory]
    [InlineData(Way.Backup)]
    [InlineData(Way.SyncFromA)]
    [InlineData(Way.SyncFromB)]
    public void DeletingOneByOneIsHeldAfterAPart(Way way)
    {
        Fill(way, 500);
        var removed = 0;
        while (true)
        {
            Remove(way, removed, 1);
            if (Run(way).Outcome == RunOutcome.Held)
            {
                break;
            }

            removed++;
            _time.Advance(TimeSpan.FromSeconds(7));
        }

        Assert.InRange(removed, 20, 125);
    }

    /// <summary>C3: what was longer ago than an hour does not count any more.</summary>
    [Theory]
    [InlineData(59, true)]
    [InlineData(61, false)]
    public void OnlyTheLastHourCounts(int minutes, bool isHeld)
    {
        Fill(Way.Backup, 200);
        Remove(Way.Backup, 0, 30);
        Assert.Equal(RunOutcome.Complete, Run(Way.Backup).Outcome);
        _time.Advance(TimeSpan.FromMinutes(minutes));
        Remove(Way.Backup, 30, 30);

        Assert.Equal(isHeld ? RunOutcome.Held : RunOutcome.Complete, Run(Way.Backup).Outcome);
    }

    /// <summary>F-SAF-2.AC3 speaks of files: one that is saved again and again is one file.</summary>
    [Fact]
    public void AFileThatIsSavedOftenCountsOnce()
    {
        Fill(Way.Backup, 4);
        for (var run = 0; run < 40; run++)
        {
            Change(Way.Backup, 0, 1, "text " + run);
            Assert.Equal(RunOutcome.Complete, Run(Way.Backup).Outcome);
        }
    }

    /// <summary>Each side has its own disaster: fifteen files here and fifteen there are not one large change.</summary>
    [Fact]
    public void TheTwoSidesAreNotAddedUp()
    {
        Fill(Way.SyncFromA, 40);
        Remove(Way.SyncFromA, 0, 15);
        Remove(Way.SyncFromB, 20, 15);

        var result = Run(Way.SyncFromA);

        Assert.Equal((RunOutcome.Complete, 30), (result.Outcome, result.Removed));
    }

    /// <summary>C4: a large change on one side holds what comes from the other as well.</summary>
    [Fact]
    public void AHeldSyncChangesNeitherSide()
    {
        Fill(Way.SyncFromA, 40);
        Remove(Way.SyncFromA, 0, 20);
        Remove(Way.SyncFromB, 30, 3);
        _places[B]["new"] = new("new", Noon);
        var before = Describe();

        var result = Run(Way.SyncFromA);

        Assert.Equal((RunOutcome.Held, before), (result.Outcome, Describe()));
        Assert.Equal((Side.A, 20), (Assert.Single(result.Large).Arose, result.Large[0].Gone));
    }

    /// <summary>C5: when both sides have a large change, both are shown.</summary>
    [Fact]
    public void BothSidesCanBeHeldAtOnce()
    {
        Fill(Way.SyncFromA, 100);
        Remove(Way.SyncFromA, 0, 30);
        Change(Way.SyncFromB, 50, 40, "locked!");

        var result = Run(Way.SyncFromA);

        Assert.Equal([(Side.A, 30, 0), (Side.B, 0, 40)], result.Large.Select(l => (l.Arose, l.Gone, l.Changed)));
    }

    /// <summary>R-BAK-001.C5: files changed in the backup by hand are put back, and nobody is asked about them.</summary>
    [Fact]
    public void ChangesInTheBackupAreRestoredWithoutAQuestion()
    {
        Fill(Way.Backup, 100);
        Change(Way.SyncFromB, 0, 30, "scribble");

        var result = Run(Way.Backup);

        Assert.Equal((RunOutcome.Complete, 30), (result.Outcome, result.Replaced));
    }

    /// <summary>Files that only the backup has were never in the original as far as is known. They count.</summary>
    [Fact]
    public void FilesThatOnlyTheBackupHasCount()
    {
        Fill(Way.Backup, 100);
        for (var i = 0; i < 30; i++)
        {
            _places[B]["extra" + i] = new("extra", Noon);
        }

        Assert.Equal(RunOutcome.Held, Run(Way.Backup).Outcome);
    }

    /// <summary>What cannot be read does not make a side hold files: everything else is gone.</summary>
    [Fact]
    public void ASideWithOnlySkippedFilesIsEmpty()
    {
        Fill(Way.Backup, 5);
        Remove(Way.Backup, 1, 4);
        _places.OnlineOnly[A] = [Path(0)];

        var result = Run(Way.Backup);

        Assert.Equal((RunOutcome.Held, 4), (result.Outcome, Assert.Single(result.Large).Gone));
        Assert.True(result.Large[0].IsEmpty);
    }

    /// <summary>An empty backup only gets copies, which put nothing at risk (R-BAK-001.C3).</summary>
    [Fact]
    public void AnEmptyBackupIsFilledAgain()
    {
        Fill(Way.Backup, 5);
        _places[B].Clear();

        Assert.Equal((RunOutcome.Complete, 5), (Run(Way.Backup).Outcome, _places[B].Count(p => p.Value is not null)));
    }

    /// <summary>TC-4 (C9): what is left of a large change is still held when it is small, and after the hour.</summary>
    [Theory]
    [InlineData(Way.Backup)]
    [InlineData(Way.SyncFromA)]
    [InlineData(Way.SyncFromB)]
    public void TheRestOfALargeChangeIsStillHeld(Way way)
    {
        Fill(way, 100);
        Remove(way, 0, 30);
        Assert.Equal(RunOutcome.Held, Run(way).Outcome);

        Restore(way, 0, 25);
        Assert.Equal(5, Assert.Single(Run(way).Large).Gone);
        _time.Advance(TimeSpan.FromHours(2));

        Assert.Equal(5, Assert.Single(Run(way).Large).Gone);
    }

    /// <summary>A held change stays held after the hour, after a restart and when it has become smaller, until it is gone.</summary>
    [Theory]
    [InlineData(Way.Backup)]
    [InlineData(Way.SyncFromA)]
    [InlineData(Way.SyncFromB)]
    public void AChangeThatWaitsStaysHeldUntilItIsGone(Way way)
    {
        Fill(way, 100);
        for (var run = 0; run < 2; run++)
        {
            Remove(way, run * 15, 15);
            Assert.Equal(run == 0 ? RunOutcome.Complete : RunOutcome.Held, Run(way).Outcome);
        }

        _time.Advance(TimeSpan.FromHours(5)); // 15 of 85 on their own would not be held
        Assert.Equal(15, Assert.Single(Run(way).Large).Gone);

        Restore(way, 15, 10);
        Assert.Equal(5, Assert.Single(Run(way).Large).Gone);

        Restore(way, 25, 5);
        Assert.Equal((RunOutcome.Complete, 0), (Run(way).Outcome, _store.GetWaiting(_link).Count));

        Remove(way, 15, 3);
        Assert.Equal((RunOutcome.Complete, 3), (Run(way) is var last ? last.Outcome : default, last.Removed));
    }

    /// <summary>C6: after "proceed" the run goes ahead, and the next small change is not asked about.</summary>
    [Theory]
    [InlineData(Way.Backup)]
    [InlineData(Way.SyncFromA)]
    [InlineData(Way.SyncFromB)]
    public void AfterProceedTheRunGoesAhead(Way way)
    {
        Fill(way, 100);
        Remove(way, 0, 60);
        Change(way, 60, 10, "new text");

        var result = Run(way, Run(way).Large);

        Assert.Equal((RunOutcome.Complete, 60, 10), (result.Outcome, result.Removed, result.Replaced));
        Assert.Equal(_places.Describe(A), _places.Describe(B));

        Remove(way, 70, 1);
        Assert.Equal(RunOutcome.Complete, Run(way).Outcome);
    }

    /// <summary>C6, TC-2: up to a tenth more files are covered by the answer; more are asked about again.</summary>
    [Theory]
    [InlineData(Way.Backup, 4, false)]
    [InlineData(Way.Backup, 5, true)]
    [InlineData(Way.Backup, 50, true)]
    [InlineData(Way.SyncFromA, 4, false)]
    [InlineData(Way.SyncFromA, 5, true)]
    [InlineData(Way.SyncFromB, 4, false)]
    [InlineData(Way.SyncFromB, 5, true)]
    public void FurtherFilesAreAskedAboutAgain(Way way, int further, bool isHeld)
    {
        Fill(way, 100);
        Remove(way, 0, 40);
        var asked = Run(way).Large;
        Remove(way, 40, further);
        var before = Describe();

        var result = Run(way, asked);

        Assert.Equal(isHeld ? RunOutcome.Held : RunOutcome.Complete, result.Outcome);
        Assert.Equal(isHeld, before == Describe());
        Assert.Equal(isHeld ? 40 + further : 0, result.Large.Sum(l => l.Gone));
    }

    /// <summary>C6: the answer counts for the files as they were shown, not for new contents.</summary>
    [Fact]
    public void AFileThatChangedAfterTheQuestionIsAFurtherOne()
    {
        Fill(Way.Backup, 100);
        Change(Way.Backup, 0, 40, "edited");
        var asked = Run(Way.Backup).Large;
        Change(Way.Backup, 0, 5, "locked by a stranger");

        Assert.Equal(RunOutcome.Held, Run(Way.Backup, asked).Outcome);
    }

    /// <summary>C2: that nothing at all is left is a new question, even when only one more file is gone.</summary>
    [Fact]
    public void ASideThatBecameEmptyIsAskedAboutAgain()
    {
        Fill(Way.Backup, 30);
        Remove(Way.Backup, 0, 29);
        var asked = Run(Way.Backup).Large;
        Remove(Way.Backup, 29, 1);

        Assert.Equal(RunOutcome.Held, Run(Way.Backup, asked).Outcome);
    }

    /// <summary>The answer about one side of a two-way sync does not count for the other.</summary>
    [Fact]
    public void AnAnswerCountsForItsSideOnly()
    {
        Fill(Way.SyncFromA, 100);
        Remove(Way.SyncFromA, 0, 30);
        var asked = Run(Way.SyncFromA).Large;
        Remove(Way.SyncFromB, 50, 30);

        Assert.Equal(RunOutcome.Held, Run(Way.SyncFromA, asked).Outcome);
    }

    /// <summary>C7, TC-2: the files are where they were, and the next run has nothing to do.</summary>
    [Theory]
    [InlineData(Way.Backup)]
    [InlineData(Way.SyncFromA)]
    [InlineData(Way.SyncFromB)]
    public void PutBackRestoresTheSideOfTheChange(Way way)
    {
        Fill(way, 100);
        var before = Describe();
        Remove(way, 0, 60);
        Change(way, 60, 10, "locked!");
        var asked = Assert.Single(Run(way).Large);

        var result = PutBack(asked);

        Assert.Equal((RunOutcome.Complete, 70), (result.Outcome, result.Copied));
        Assert.Equal(before, Describe());
        Assert.Equal(10, _places.Aside.Count(f => f.Root == Here(way) && f.File.Contents == "locked!"));
        Assert.All(_places.Rules, r => Assert.True(r!.KeepDays >= 30)); // the task keeps nothing

        var next = Run(way);
        Assert.Equal((RunOutcome.Complete, 0, 0, 0), (next.Outcome, next.Copied, next.Replaced, next.Removed));
        Assert.Equal(before, Describe());
    }

    /// <summary>C7: an empty side gets its folders and all its files again.</summary>
    [Theory]
    [InlineData(Way.Backup)]
    [InlineData(Way.SyncFromA)]
    [InlineData(Way.SyncFromB)]
    public void PutBackFillsAnEmptySide(Way way)
    {
        Fill(way, 5);
        var before = Describe();
        _places[Here(way)].Clear();
        var asked = Assert.Single(Run(way).Large);
        Assert.True(asked.IsEmpty);

        Assert.Equal((RunOutcome.Complete, 5), (PutBack(asked) is var result ? result.Outcome : default, result.Copied));
        Assert.Equal(before, Describe());
        Assert.Equal(RunOutcome.Complete, Run(way).Outcome);
    }

    public static TheoryData<Way, int> EveryFileOfAPutBack()
    {
        TheoryData<Way, int> data = [];
        foreach (var way in Enum.GetValues<Way>())
        {
            for (var after = 0; after < 20; after++)
            {
                data.Add(way, after);
            }
        }

        return data;
    }

    /// <summary>C7: when it is cut off, no file is removed on the other side; it can go on where it was.</summary>
    [Theory]
    [MemberData(nameof(EveryFileOfAPutBack))]
    public void PutBackThatIsInterruptedLosesNothing(Way way, int after)
    {
        Fill(way, 40);
        var before = Describe();
        Remove(way, 0, 20);
        var asked = Assert.Single(Run(way).Large);
        using var stop = new CancellationTokenSource();
        var copies = 0;
        _places.BeforeCopy = _ =>
        {
            if (copies++ == after)
            {
                stop.Cancel();
            }
        };

        var result = PutBack(asked, stop.Token);

        Assert.Equal((RunOutcome.Stopped, after), (result.Outcome, result.Copied));
        _places.BeforeCopy = null;
        var again = Run(way);
        Assert.Equal((RunOutcome.Held, 20 - after), (again.Outcome, Assert.Single(again.Large).Gone));

        Assert.Equal(RunOutcome.Complete, PutBack(Assert.Single(again.Large)).Outcome);
        Assert.Equal(before, Describe());
    }

    /// <summary>C7: a file that cannot be put back is reported, and stays where it is until the user agrees.</summary>
    [Theory]
    [InlineData(Way.Backup)]
    [InlineData(Way.SyncFromA)]
    [InlineData(Way.SyncFromB)]
    public void AFileThatCannotBePutBackIsReportedAndKept(Way way)
    {
        Fill(way, 40);
        Remove(way, 0, 20);
        var asked = Assert.Single(Run(way).Large);
        _places.BeforeCopy = path =>
        {
            if (path == Path(3))
            {
                throw new IOException();
            }
        };

        var result = PutBack(asked);

        Assert.Equal((RunOutcome.CompleteWithSkips, 19), (result.Outcome, result.Copied));
        Assert.Equal(new SkippedPath(Path(3), SkipReason.CopyFailed), Assert.Single(result.Skipped));
        _places.BeforeCopy = null;
        Assert.Equal((RunOutcome.Held, 1), (Run(way) is var next ? next.Outcome : default, Assert.Single(next.Large).Gone));
        Assert.True(_places[There(way)].ContainsKey(Path(3)));
    }

    /// <summary>R-SYN-003.C1: what appeared or changed after the question is not overwritten.</summary>
    [Fact]
    public void PutBackLeavesWhatChangedSince()
    {
        Fill(Way.Backup, 40);
        Remove(Way.Backup, 0, 15);
        Change(Way.Backup, 15, 10, "edited");
        var asked = Assert.Single(Run(Way.Backup).Large);
        Change(Way.Backup, 0, 1, "written anew");
        Change(Way.Backup, 15, 1, "edited again");
        Restore(Way.Backup, 1, 1);
        Change(Way.SyncFromB, 2, 1, "scribble");

        var result = PutBack(asked);

        Assert.Equal([Path(0), Path(15), Path(2)], result.Skipped.Select(s => s.Path).Order(StringComparer.Ordinal));
        Assert.All(result.Skipped, s => Assert.Equal(SkipReason.ChangedSince, s.Reason));
        Assert.Equal(21, result.Copied);
        Assert.Equal("written anew", _places[A][Path(0)]!.Contents);
        Assert.Equal("edited again", _places[A][Path(15)]!.Contents);
    }

    /// <summary>R-CPY-001.C7: the files that have no room are reported.</summary>
    [Fact]
    public void PutBackStopsAtAFullDrive()
    {
        Fill(Way.Backup, 5);
        _places[A].Clear();
        var asked = Assert.Single(Run(Way.Backup).Large);
        _room = new DriveRoom(1, 1_000_000);

        var result = PutBack(asked);

        Assert.Equal((RunOutcome.CompleteWithSkips, 0), (result.Outcome, result.Copied));
        Assert.All(result.Skipped, s => Assert.Equal(SkipReason.NoRoom, s.Reason));
        Assert.Equal(5, result.Skipped.Count);
    }

    /// <summary>R-PLC-003.C8: nothing is done when either place is away.</summary>
    [Theory]
    [InlineData(A)]
    [InlineData(B)]
    public void PutBackNeedsBothPlaces(string away)
    {
        Fill(Way.Backup, 5);
        _places[A].Clear();
        var asked = Assert.Single(Run(Way.Backup).Large);
        _places.Remove(away);

        Assert.Equal(RunOutcome.Failed, PutBack(asked).Outcome);
    }

    /// <summary>A folder that took the name of a file is left; the file stays on the other side.</summary>
    [Fact]
    public void PutBackLeavesAFolderInTheWay()
    {
        Fill(Way.Backup, 5);
        _places[A].Clear();
        _places[A][Path(0)] = null;
        var asked = Assert.Single(Run(Way.Backup).Large);
        Assert.Equal(5, asked.Gone);

        var result = PutBack(asked);

        Assert.Equal((4, new SkippedPath(Path(0), SkipReason.FileAndFolder)), (result.Copied, Assert.Single(result.Skipped)));
    }

    /// <summary>C8, TC-3: BackSync looks whether the change is still there, and changes neither side for it.</summary>
    [Fact]
    public void LookingWithdrawsAChangeThatIsGone()
    {
        Fill(Way.Backup, 40);
        Remove(Way.Backup, 0, 20);
        Run(Way.Backup);
        var before = Describe();
        Assert.Equal(20, Assert.Single(Look()!.Large).Gone);
        Assert.Equal(before, Describe());

        _time.Advance(TimeSpan.FromHours(2));
        Restore(Way.Backup, 0, 19);
        Assert.Equal(1, Assert.Single(Look()!.Large).Gone);

        Restore(Way.Backup, 19, 1);
        Assert.Equal((0, 0), (Look() is var last ? last!.Large.Count : -1, last!.Waiting.Count));
    }

    /// <summary>C8: a place that is away, or files that cannot be judged, do not withdraw the question.</summary>
    [Fact]
    public void WhatCannotBeSeenIsNotTakenForGone()
    {
        Fill(Way.Backup, 5);
        _places[A].Clear();
        Run(Way.Backup);
        _places.OnlineOnly[B] = [.. _places[B].Keys];
        Assert.Equal((0, 5), (Look() is var look ? look!.Large.Count : -1, look!.Waiting.Count));

        _places.OnlineOnly.Clear();
        _places.Remove(A);
        Assert.Null(Look());
        Assert.Equal(5, _store.GetWaiting(_link).Count);
    }

    /// <summary>C5, TC-3: the question names the folders concerned with their numbers, the most files first.</summary>
    [Fact]
    public void TheFoldersConcernedAreCounted()
    {
        var files = new List<ChangedFile>();
        Add("2025", 120);
        Add("2024", 212);
        Add("Scans/old", 8);
        files.Add(new(new("loose.txt", false, 1, Noon), null));

        var change = new LargeChange(Side.A, files, [], 500, 0, false);

        Assert.Equal([new("2024", 212), new("2025", 120), new("Scans/old", 8), new("", 1)], change.ByFolder());

        void Add(string folder, int count) =>
            files.AddRange(Enumerable.Range(0, count).Select(i => new ChangedFile(new($"{folder}/{i}.jpg", false, 1, Noon), null)));
    }

    private static string Path(int file) => $"{file % 3}/f{file:000}";

    private static string Here(Way way) => way == Way.SyncFromB ? B : A;

    /// <summary>R-SAF-002.TC-6 (C8) for folders kept the same: the question is withdrawn when the files are back, on either side.</summary>
    [Theory]
    [InlineData(Way.SyncFromA)]
    [InlineData(Way.SyncFromB)]
    public void ALookSeesWhetherTheChangeOfATwoWaySyncIsStillThere(Way way)
    {
        Fill(way, 40);
        Remove(way, 0, 20);
        Assert.Equal(RunOutcome.Held, Run(way).Outcome);

        var seen = Engine().LookAtSync(A, B, _store, _link, default);
        Assert.Equal((Arose(way), 20), (Assert.Single(seen!.Large).Arose, seen.Large[0].Files.Count));
        Assert.Equal(20, seen.Waiting.Count);

        Restore(way, 0, 20);
        seen = Engine().LookAtSync(A, B, _store, _link, default);
        Assert.Empty(seen!.Large);
        Assert.Empty(seen.Waiting);
    }

    private static string There(Way way) => way == Way.SyncFromB ? A : B;

    private static Side Arose(Way way) => way == Way.SyncFromB ? Side.B : Side.A;

    /// <summary>Both sides hold the files, and have been matched.</summary>
    private void Fill(Way way, int files)
    {
        for (var i = 0; i < files; i++)
        {
            _places[A][$"{i % 3}"] = null;
            _places[A][Path(i)] = new("text", Noon);
        }

        Assert.Equal((RunOutcome.Complete, files), (Run(way) is var result ? result.Outcome : default, result.Copied));
    }

    private void Remove(Way way, int from, int count)
    {
        for (var i = from; i < from + count; i++)
        {
            Assert.True(_places[Here(way)].Remove(Path(i)));
        }
    }

    private void Change(Way way, int from, int count, string contents)
    {
        for (var i = from; i < from + count; i++)
        {
            _places[Here(way)][Path(i)] = new(contents, _time.GetUtcNow().UtcDateTime.AddMinutes(1));
        }
    }

    private void Restore(Way way, int from, int count)
    {
        for (var i = from; i < from + count; i++)
        {
            _places[Here(way)][Path(i)] = _places[There(way)][Path(i)];
        }
    }

    private string Describe() => _places.Describe(A) + "//" + _places.Describe(B);

    private SyncEngine Engine() => new(_places, _places, new FakeRoom(() => _room), _time);

    // A new engine each time, as after a restart: what it has to know is in the store.
    private RunResult Run(Way way, IReadOnlyList<LargeChange>? agreed = null) => way == Way.Backup
        ? Engine().RunBackup(A, B, _store, _link, Rule, null, agreed, null, default)
        : Engine().RunSync(A, B, _store, _link, Rule, Matches.Done, agreed, null, default);

    private RunResult PutBack(LargeChange change, CancellationToken stop = default) =>
        Engine().PutBack(A, B, _store, _link, Rule, change, HistoryRun.None, stop);

    private LargeChangeLook? Look() => Engine().LookAtBackup(A, B, _store, _link, default);
}
