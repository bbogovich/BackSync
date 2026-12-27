namespace BackSync.Core.Tests;

/// <summary>R-SAF-001.TC-1 and TC-2, and R-RUN-001.TC-2: what two-way runs do with a file in question, on places in memory.</summary>
public sealed class FileQuestionTests : IDisposable
{
    private const string A = "laptop:";
    private const string B = "nas:";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Papers", Noon, 90);

    private static readonly MemoryPlaces.StoredFile Old = new("old", Noon);
    private static readonly MemoryPlaces.StoredFile Mine = new("mine, longer", Noon.AddDays(1));
    private static readonly MemoryPlaces.StoredFile Yours = new("yours", Noon.AddDays(2));

    private readonly MemoryPlaces _places = new();
    private readonly MemoryStore _store = new();
    private readonly Guid _link = Guid.NewGuid();
    private readonly FakeTime _time = new(new DateTimeOffset(Noon));

    public FileQuestionTests()
    {
        _ = (_places[A], _places[B]);
        _store.SaveBaseline(_link, [Matches.Root]);
    }

    public void Dispose() => _store.Dispose();

    private RunResult Run(SetAsideRule? rule = null, SyncMatch? match = null, Func<long, bool>? putsOff = null) =>
        new SyncEngine(_places, _places, new FakeRoom(), _time)
            .RunSync(A, B, _store, _link, rule ?? Rule, match ?? Matches.Done, null, null, default, putsOff: putsOff);

    private OpenQuestion Open() => Assert.Single(_store.GetQuestions());

    private void Answer(FileAnswer answer) => Assert.True(_store.AnswerQuestion(Open().Id, answer));

    /// <summary>Both sides agree on the file, and then each gets what is given; null deletes it.</summary>
    private void Raise(MemoryPlaces.StoredFile? a, MemoryPlaces.StoredFile? b, string path = "Budget.xlsx")
    {
        _places[A][path] = _places[A]["other"] = Old;
        Run();
        Put(A, path, a);
        Put(B, path, b);
        Run();
    }

    private void Put(string root, string path, MemoryPlaces.StoredFile? file)
    {
        _places[root].Remove(path);
        if (file is not null)
        {
            _places[root][path] = file;
        }
    }

    private MemoryPlaces.StoredFile? At(string root, string path = "Budget.xlsx") => _places[root].GetValueOrDefault(path);

    private void AssertSettled(int aside = 1)
    {
        Assert.Empty(_store.GetQuestions());
        Assert.Equal(_places.Describe(A), _places.Describe(B));
        Assert.Equal(aside, _places.Aside.Count);
        var writes = _places.WrittenRoots.Count;
        Assert.Equal(RunOutcome.Complete, Run().Outcome);
        Assert.Equal(writes, _places.WrittenRoots.Count);
    }

    /// <summary>TC-1 (C1, C2, V1): 20 other files are copied, and the file stays as it is on both sides over five more runs.</summary>
    [Fact]
    public void AFileInQuestionIsNotTouchedAndTheOthersAreCopied()
    {
        for (var i = 0; i < 100; i++)
        {
            _places[A][$"f{i}"] = Old;
        }

        Run();
        _places[A]["f0"] = Mine;
        _places[B]["f0"] = Yours;
        for (var i = 1; i <= 20; i++)
        {
            _places[A][$"f{i}"] = Mine;
        }

        Assert.Equal(20, Run().Replaced);
        var asked = Open();
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal((RunOutcome.CompleteWithSkips, 1), (Run().Outcome, _store.GetQuestions().Count));
        }

        Assert.Equal((Mine, Yours), (At(A, "f0"), At(B, "f0")));
        Assert.Equal(asked, Open());
        Assert.Equal((_link, "f0", QuestionKind.TwoVersions, Noon), (asked.LinkId, asked.Asked.Path, asked.Asked.Kind, asked.RaisedUtc));
        Assert.Equal((Mine.ModifiedUtc, Yours.ModifiedUtc), (asked.Asked.A!.ModifiedUtc, asked.Asked.B!.ModifiedUtc));
    }

    /// <summary>TC-1 (C7): the user makes both sides equal by hand, with the same time or with another, or deletes both.</summary>
    [Theory]
    [InlineData(true, 0)]
    [InlineData(true, 5)]
    [InlineData(false, 0)]
    public void AQuestionGoesAwayWhenBothSidesAreEqual(bool isKept, int days)
    {
        Raise(Mine, Yours);

        Put(A, "Budget.xlsx", isKept ? Yours with { ModifiedUtc = Yours.ModifiedUtc.AddDays(days) } : null);
        Put(B, "Budget.xlsx", isKept ? Yours : null);

        Assert.Equal(RunOutcome.Complete, Run().Outcome);
        Assert.Empty(_store.GetQuestions());
        Assert.Empty(_places.Aside);
    }

    /// <summary>C1, V1: one side goes back to the last common state or loses the file. Neither lets a run decide.</summary>
    [Fact]
    public void ASideThatChangesDuringAQuestionIsAskedAboutAgain()
    {
        Raise(Mine, Yours);
        var first = Open();

        Put(A, "Budget.xlsx", Old);
        Run();
        Assert.Equal((Old, Yours), (At(A), At(B)));
        Assert.NotEqual(first.Id, Open().Id);
        Assert.Equal(Old.ModifiedUtc, Open().Asked.A!.ModifiedUtc);

        Put(A, "Budget.xlsx", null);
        Run();
        Assert.Equal((null, Yours), (At(A), At(B)));
        Assert.Equal((QuestionKind.EditedAndDeleted, null), (Open().Asked.Kind, Open().Asked.A));
        Assert.Empty(_places.Aside);
    }

    /// <summary>A question from the first match has no common state. A side that then loses the file does not get it back unasked.</summary>
    [Fact]
    public void AQuestionWithoutACommonStateStaysOneWhenASideLosesTheFile()
    {
        _places[A]["f"] = Mine;
        _places[B]["f"] = Yours;
        Run();
        Put(B, "f", null);

        Run();

        Assert.Equal(QuestionKind.EditedAndDeleted, Open().Asked.Kind);
        Assert.Null(At(B, "f"));
    }

    /// <summary>Files of the same size are read to raise the question, and not again at each run.</summary>
    [Fact]
    public void FilesInQuestionAreReadOnce()
    {
        Raise(Yours, Yours with { Contents = "YOURS" });
        Assert.Equal(2, _places.Read.Count);

        Run();

        Assert.Equal(2, _places.Read.Count);
        Answer(FileAnswer.Second);
        Run();
        Assert.Equal("YOURS", At(A)!.Contents);
        AssertSettled();
    }

    /// <summary>TC-2 (C4): "first" and "second" put the version on both sides, and the other one is set aside.</summary>
    [Theory]
    [InlineData(FileAnswer.First, B)]
    [InlineData(FileAnswer.Second, A)]
    public void TheChosenVersionGoesToBothSides(FileAnswer answer, string replaced)
    {
        Raise(Mine, Yours);
        Answer(answer);

        Assert.Equal((RunOutcome.Complete, 1), (Run().Outcome, _places.Aside.Count));

        var (chosen, other) = answer == FileAnswer.First ? (Mine, Yours) : (Yours, Mine);
        Assert.Equal((chosen, chosen), (At(A), At(B)));
        Assert.Equal((replaced, "Budget.xlsx", other), _places.Aside[0]);
        AssertSettled();
    }

    /// <summary>TC-2 (C4): "both" gives the second side's version a name of its own.</summary>
    [Fact]
    public void BothVersionsAreKept()
    {
        Raise(Mine, Yours);
        Answer(FileAnswer.Both);

        Run();

        Assert.Equal((Mine, Mine), (At(A), At(B)));
        Assert.Equal((Yours, Yours), (At(A, "Budget (from NAS).xlsx"), At(B, "Budget (from NAS).xlsx")));
        AssertSettled();
    }

    /// <summary>R-RUN-001.TC-2 (C6): "both" waits as a whole while one of the versions is too large, whichever it is, and keeps its answer.</summary>
    [Theory]
    [InlineData(200, 1)]
    [InlineData(1, 200)]
    public void BothVersionsWaitWhileOneOfThemIsPutOff(int megabytesOfMine, int megabytesOfYours)
    {
        var mine = Mine with { Size = megabytesOfMine * 1024L * 1024 };
        var yours = Yours with { Size = megabytesOfYours * 1024L * 1024 };
        Raise(mine, yours);
        Answer(FileAnswer.Both);
        var asked = Open();
        var baseline = _store.GetBaseline(_link);
        _places.WrittenRoots.Clear();

        var result = Run(putsOff: size => size > Scheduler.LargeCopy);

        Assert.Equal((RunOutcome.CompleteWithSkips, 0, 0), (result.Outcome, result.Copied, result.Replaced));
        Assert.Equal(new SkippedPath("Budget.xlsx", SkipReason.SavesPower), Assert.Single(result.Skipped));
        Assert.Empty(_places.WrittenRoots);
        Assert.Equal((mine, yours), (At(A), At(B)));
        Assert.Equal((asked, FileAnswer.Both), (Open(), Open().Answer));
        Assert.Equal(baseline, _store.GetBaseline(_link));

        Run();

        Assert.Equal((mine, mine), (At(A), At(B)));
        Assert.Equal((yours, yours), (At(A, "Budget (from NAS).xlsx"), At(B, "Budget (from NAS).xlsx")));
        AssertSettled();
    }

    /// <summary>C4: the name is one that a second version from before does not have.</summary>
    [Fact]
    public void ANameThatWasTakenByAnEarlierSecondVersionIsNotUsedAgain()
    {
        Raise(Mine, Yours);
        Answer(FileAnswer.Both);
        Run();
        Put(A, "Budget.xlsx", Old);
        Put(B, "Budget.xlsx", Yours);
        Run();
        Answer(FileAnswer.Both);
        Put(A, "Budget (from NAS).xlsx", null); // goes from the other side in the same run

        Run();

        Assert.Equal((Old, Yours), (At(A), At(A, "Budget (from NAS) 2.xlsx")));
        Assert.Equal(_places.Describe(A), _places.Describe(B));
    }

    /// <summary>TC-2 (C4): one side changed the file and the other deleted it; "delete" sets it aside.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFileThatOneSideDeletedIsKeptOrDeletedOnBoth(bool isOnA)
    {
        foreach (var answer in new[] { isOnA ? FileAnswer.First : FileAnswer.Second, FileAnswer.Delete })
        {
            Raise(isOnA ? Mine : null, isOnA ? null : Mine);
            _places.Aside.Clear();
            Assert.Equal(QuestionKind.EditedAndDeleted, Open().Asked.Kind);
            Answer(answer);

            Run();

            var left = answer == FileAnswer.Delete ? null : Mine;
            Assert.Equal((left, left), (At(A), At(B)));
            Assert.Empty(_store.GetQuestions());
        }

        Assert.Equal((isOnA ? A : B, "Budget.xlsx", Mine), Assert.Single(_places.Aside));
    }

    /// <summary>An answer that does not fit the question decides nothing.</summary>
    [Theory]
    [InlineData(true, FileAnswer.Delete)]
    [InlineData(false, FileAnswer.Both)]
    [InlineData(false, FileAnswer.Second)]
    public void AnAnswerThatDoesNotFitChangesNothing(bool isOnB, FileAnswer answer)
    {
        Raise(Mine, isOnB ? Yours : null);
        Answer(answer);

        Run();

        Assert.Equal((Mine, isOnB ? Yours : null), (At(A), At(B)));
        Assert.Null(Open().Answer);
    }

    /// <summary>TC-2 (C5): a version that changed after the question was shown is asked about again, whichever was chosen.</summary>
    [Theory]
    [InlineData(FileAnswer.First, true)]
    [InlineData(FileAnswer.First, false)]
    [InlineData(FileAnswer.Second, true)]
    [InlineData(FileAnswer.Both, false)]
    public void AnAnswerDoesNotCountForAVersionThatWasNotShown(FileAnswer answer, bool isFirst)
    {
        Raise(Mine, Yours);
        Answer(answer);
        var newer = new MemoryPlaces.StoredFile("a third version", Noon.AddDays(3));
        Put(isFirst ? A : B, "Budget.xlsx", newer);

        Run();

        Assert.Equal((isFirst ? newer : Mine, isFirst ? Yours : newer), (At(A), At(B)));
        Assert.Null(Open().Answer);
        Assert.Equal(newer.ModifiedUtc, (isFirst ? Open().Asked.A : Open().Asked.B)!.ModifiedUtc);
        Assert.Empty(_places.Aside);
    }

    /// <summary>C5: changed between the scan of the run and its step. The next run asks.</summary>
    [Fact]
    public void AVersionThatChangesDuringTheRunIsAskedAboutByTheNext()
    {
        Raise(Mine, Yours);
        Answer(FileAnswer.First);
        var newer = Yours with { ModifiedUtc = Noon.AddDays(4) };
        var places = new ChangesBeforeStep(_places, () => Put(B, "Budget.xlsx", newer));
        new SyncEngine(places, _places, new FakeRoom(), _time).RunSync(A, B, _store, _link, Rule, Matches.Done, null, null, default);

        Assert.Equal((Mine, newer), (At(A), At(B)));
        Assert.Single(_store.GetQuestions());
        Run();
        Assert.Equal((null, newer.ModifiedUtc), (Open().Answer, Open().Asked.B!.ModifiedUtc));
    }

    /// <summary>TC-2 (C6): the answer waits while the NAS is away.</summary>
    [Fact]
    public void AnAnswerWaitsUntilBothSidesAreThere()
    {
        Raise(Mine, Yours);
        Answer(FileAnswer.First);
        var nas = _places[B].ToList();
        _places.Remove(B);

        Assert.Equal(RunOutcome.Failed, Run().Outcome);
        Assert.Equal((Mine, FileAnswer.First), (At(A), Open().Answer));

        nas.ForEach(f => _places[B][f.Key] = f.Value);
        Run();
        Assert.Equal((Mine, Mine), (At(A), At(B)));
        AssertSettled();
    }

    /// <summary>C1, C6: a file that a run cannot see is not taken for deleted. Its question and its answer stay.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(FileAnswer.First)]
    [InlineData(FileAnswer.Second)]
    public void AFileThatCannotBeReadStaysInQuestion(FileAnswer? answer)
    {
        Raise(Mine, Yours);
        if (answer is { } given)
        {
            Answer(given);
        }

        var before = Open();
        _places.OnlineOnly[B] = ["Budget.xlsx"];

        Run();

        Assert.Equal((Mine, Yours), (At(A), At(B)));
        Assert.Equal(before, Open());
        Assert.Empty(_places.Aside);
        if (answer is not null)
        {
            _places.OnlineOnly.Clear();
            Run();
            AssertSettled();
        }
    }

    /// <summary>C4: an answer that cannot be carried out now is not lost.</summary>
    [Fact]
    public void AnAnswerIsTriedAgainWhenItFails()
    {
        Raise(Mine, Yours);
        Answer(FileAnswer.First);
        _places.BeforeCopy = _ => throw new IOException();

        Assert.Equal("Budget.xlsx", Assert.Single(Run().Skipped).Path);
        Assert.Equal((FileAnswer.First, Yours), (Open().Answer, At(B)));

        _places.BeforeCopy = null;
        Run();
        AssertSettled();
    }

    /// <summary>A run that is stopped keeps the answers that it did not come to.</summary>
    [Fact]
    public void AStoppedRunKeepsTheAnswer()
    {
        Raise(Mine, Yours);
        Answer(FileAnswer.First);
        _places.BeforeCopy = _ => throw new OperationCanceledException();

        Assert.Equal(RunOutcome.Stopped, Run().Outcome);

        Assert.Equal(FileAnswer.First, Open().Answer);
    }

    /// <summary>C4: the version that is not chosen can be brought back for 30 days, also when the task keeps nothing.</summary>
    [Theory]
    [InlineData(FileAnswer.First)]
    [InlineData(FileAnswer.Delete)]
    public void TheOtherVersionIsKeptForThirtyDaysAtLeast(FileAnswer answer)
    {
        Raise(Mine, answer == FileAnswer.Delete ? null : Yours);
        Answer(answer);

        Run(Rule with { KeepDays = 0 });

        Assert.Equal(30, Assert.Single(_places.Rules)!.KeepDays);
    }

    /// <summary>The user has decided about each file, so many answers at once are no large change (R-SAF-002).</summary>
    [Fact]
    public void AnswersAreNotALargeChange()
    {
        for (var i = 0; i < 30; i++)
        {
            _places[A][$"f{i}"] = Old;
        }

        Run();
        for (var i = 0; i < 30; i++)
        {
            (_places[A][$"f{i}"], _places[B][$"f{i}"]) = (Mine, Yours);
        }

        Run();
        foreach (var question in _store.GetQuestions())
        {
            _store.AnswerQuestion(question.Id, FileAnswer.First);
        }

        Assert.Equal((RunOutcome.Complete, 30), (Run().Outcome, _places.Aside.Count));
        Assert.Empty(_store.GetRecentChanges(_link, Noon.AddDays(-1)));
    }

    /// <summary>R-SYN-001.C7: a file on one side and a folder on the other. Either can be chosen, and all of the other is set aside.</summary>
    [Theory]
    [InlineData(FileAnswer.First)]
    [InlineData(FileAnswer.Second)]
    public void AFileOrTheFolderInItsPlaceIsKept(FileAnswer answer)
    {
        _places[A]["p"] = Old;
        Run();
        PutFolder();
        Run();
        Assert.Equal((true, 17), (Open().Asked.B!.IsFolder, Open().Asked.B!.Size));
        Answer(answer);

        Assert.Equal(RunOutcome.Complete, Run().Outcome);

        var isFile = answer == FileAnswer.First;
        Assert.Equal(isFile ? ["p"] : ["p", "p/deep", "p/deep/2", "p/x"], _places[A].Keys);
        Assert.Equal(
            isFile ? [(B, "p/deep/2"), (B, "p/x")] : [(A, "p")], _places.Aside.Select(f => (f.Root, f.Path)).Order());
        AssertSettled(isFile ? 2 : 1);
    }

    /// <summary>C5 for a folder: something in it has changed since.</summary>
    [Fact]
    public void AFolderThatChangedSinceIsAskedAboutAgain()
    {
        _places[A]["p"] = Old;
        Run();
        PutFolder();
        Run();
        Answer(FileAnswer.First);
        _places[B]["p/deep/2"] = Mine with { ModifiedUtc = Noon.AddDays(9) };

        Run();

        Assert.Null(Open().Answer);
        Assert.Empty(_places.Aside);
    }

    /// <summary>A folder with something in it that cannot be read is not cleared away; the answer waits.</summary>
    [Fact]
    public void AFolderWithAFileThatCannotBeReadIsNotRemoved()
    {
        _places[A]["p"] = Old;
        Run();
        PutFolder();
        _places.OnlineOnly[B] = ["p/x"];
        Run();
        Answer(FileAnswer.First);

        var result = Run();

        Assert.Equal(SkipReason.FileAndFolder, result.Skipped.Single(s => s.Path == "p").Reason);
        Assert.Empty(_places.Aside);
        Assert.Equal(FileAnswer.First, Open().Answer);
    }

    /// <summary>What was in the folder before must not make its files look deleted when the folder is chosen.</summary>
    [Fact]
    public void AChosenFolderIsCopiedWhole()
    {
        _places[A]["p"] = null;
        _places[A]["p/x"] = _places[A]["p/y"] = Old;
        Run();
        _places[A].Remove("p/x");
        _places[A].Remove("p/y");
        _places[A]["p"] = Mine;
        Run();
        Answer(FileAnswer.Second);

        Run();

        Assert.Equal(["p", "p/x", "p/y"], _places[A].Keys);
        AssertSettled();
    }

    /// <summary>R-SYN-002.C1: until the first match is completed again nothing is removed, and no question is decided by it.</summary>
    [Fact]
    public void AnAnswerWaitsForTheFirstMatch()
    {
        Raise(Mine, null);
        Answer(FileAnswer.Delete);
        _store.RemoveFromBaseline(_link, [""]);
        var match = Matches.New;
        var shown = Run(match: match).Comparison!;

        Run(match: match with { Answer = new MatchAnswer(MatchChoice.Newer, shown) });

        Assert.Equal((Mine, null, FileAnswer.Delete), (At(A), At(B), Open().Answer));
        Run();
        Assert.Null(At(A));
        Assert.Empty(_store.GetQuestions());
    }

    /// <summary>R-SYN-002.C8, C12: "one by one" leaves a question for each file, which is stored.</summary>
    [Fact]
    public void TheFirstMatchLeavesItsQuestions()
    {
        (_places[A]["f"], _places[B]["f"]) = (Mine, Yours);
        _store.RemoveFromBaseline(_link, [""]);
        var shown = Run(match: Matches.New).Comparison!;
        Assert.Empty(_store.GetQuestions());

        Run(match: Matches.New with { Answer = new MatchAnswer(MatchChoice.OneByOne, shown) });

        Assert.Equal("f", Open().Asked.Path);
        Answer(FileAnswer.Both);
        Run();
        Assert.Equal(Yours, At(A, "f (from NAS)"));
    }

    private void PutFolder()
    {
        _places[B]["p"] = null;
        _places[B]["p/x"] = Yours;
        _places[B]["p/deep"] = null;
        _places[B]["p/deep/2"] = Mine;
    }

    /// <summary>Changes a place after the two scans of a run.</summary>
    private sealed class ChangesBeforeStep(IScanner places, Action change) : IScanner
    {
        private int _scans;

        public ScanResult Scan(string root, CancellationToken cancellationToken)
        {
            var result = places.Scan(root, cancellationToken);
            if (++_scans == 2)
            {
                change();
            }

            return result;
        }

        public FileEntry? Find(string root, string path) => places.Find(root, path);

        public bool IsPresent(string root) => places.IsPresent(root);
    }
}
