namespace BackSync.Core.Tests;

/// <summary>R-SYN-001.TC-3 and TC-5, R-SYN-003.TC-2 and TC-3, and R-RUN-001.TC-2: two-way runs on places in memory.</summary>
public sealed class SyncRunTests : IDisposable
{
    private const string A = "laptop:";
    private const string B = "nas:";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Papers", Noon, 30);

    private readonly MemoryPlaces _places = new();
    private readonly MemoryStore _store = new();
    private readonly Guid _link = Guid.NewGuid();

    public SyncRunTests()
    {
        _ = (_places[A], _places[B]);
        _store.SaveBaseline(_link, [Matches.Root]);
    }

    public void Dispose() => _store.Dispose();

    private RunResult Run(
        IProgress<RunProgress>? progress = null, IDriveRoom? room = null, IReadOnlyList<LargeChange>? agreed = null,
        Func<long, bool>? putsOff = null) =>
        new SyncEngine(_places, _places, room ?? new FakeRoom())
            .RunSync(A, B, _store, _link, Rule, Matches.Done, agreed, progress, default, putsOff: putsOff);

    private SyncPlan Plan() => SyncPlanner.Plan(
        _places.Scan(A, default), _places.Scan(B, default), _store.GetBaseline(_link), long.MaxValue, long.MaxValue, null,
        new FileQuestions(_store, _link, "NAS", Noon, HistoryRun.None));

    /// <summary>TC-3 (C4): equal contents with other times are agreed without a copy.</summary>
    [Fact]
    public void TheSameNewContentsOnBothSidesAreAgreed()
    {
        _places[A]["f"] = new("same", Noon);
        _places[B]["f"] = new("same", Noon.AddYears(-3));

        var result = Run();

        Assert.Equal((RunOutcome.Complete, 0, 0), (result.Outcome, result.Copied, result.Replaced));
        Assert.Empty(result.Questions);
        Assert.Empty(_places.WrittenRoots);
        var entry = Assert.Single(_store.GetBaseline(_link).Except([Matches.Root]));
        Assert.Equal(("f", 4L, Noon, 4L, Noon.AddYears(-3)), (entry.Path, entry.SizeA, entry.TimeAUtc, entry.SizeB, entry.TimeBUtc));
    }

    /// <summary>C5: other contents of the same size are a question, and no success (R-HLT-001.C2).</summary>
    [Fact]
    public void OtherContentsOfTheSameSizeAreAQuestion()
    {
        _places[A]["f"] = new("mine", Noon);
        _places[B]["f"] = new("your", Noon);

        var result = Run();

        Assert.Equal(RunOutcome.CompleteWithSkips, result.Outcome);
        Assert.Equal((QuestionKind.TwoVersions, "f"), (Assert.Single(result.Questions).Kind, result.Questions[0].Path));
        Assert.Empty(result.Skipped);
        Assert.Empty(_places.WrittenRoots);
        Assert.Equal([Matches.Root], _store.GetBaseline(_link));
    }

    [Fact]
    public void ARunCopiesReplacesAndRemovesOnBothSides()
    {
        _places[A]["a"] = _places[A]["b"] = _places[A]["c"] = _places[A]["d"] = new("1", Noon);
        Assert.Equal((RunOutcome.Complete, 4), (Run().Outcome, _places[B].Count));
        _places[A]["a"] = new("22", Noon.AddDays(1));
        _places[B]["b"] = new("333", Noon.AddDays(-1));
        _places[A].Remove("c");
        _places[B].Remove("d");
        _places[B]["e"] = new("4", Noon);

        var result = Run();

        Assert.Equal((RunOutcome.Complete, 1, 2, 2), (result.Outcome, result.Copied, result.Replaced, result.Removed));
        Assert.Equal(["a", "b", "e"], _places[A].Keys);
        Assert.Equal(_places.Describe(A), _places.Describe(B));
        Assert.Equal([(A, "b"), (A, "d"), (B, "a"), (B, "c")], _places.Aside.Select(f => (f.Root, f.Path)).Order());
    }

    /// <summary>R-SYN-003.TC-2 (C1): changed on either side between the scan and its step, for a copy, a removal and a comparison.</summary>
    [Fact]
    public void AFileEditedAfterTheScanWaitsForTheNextRun()
    {
        _places[A]["copied"] = _places[A]["removed"] = _places[A]["target"] = new("1", Noon);
        Run();
        _places[A]["copied"] = _places[A]["target"] = new("22", Noon.AddDays(1));
        _places[A].Remove("removed");
        _places[A]["compared"] = _places[B]["compared"] = new("x", Noon);
        _places[A]["appears"] = new("x", Noon);
        var baseline = _store.GetBaseline(_link);
        _places.WrittenRoots.Clear();

        var result = Run(new AfterTheScan(() =>
        {
            _places[A]["copied"] = new("333", Noon.AddDays(2));
            _places[B]["removed"] = _places[B]["target"] = new("4444", Noon.AddDays(2));
            _places[B]["compared"] = new("y", Noon.AddDays(2));
            _places[B]["appears"] = new("z", Noon);
        }));

        Assert.Equal(RunOutcome.CompleteWithSkips, result.Outcome);
        Assert.Equal(
            ["appears", "compared", "copied", "removed", "target"],
            result.Skipped.Where(s => s.Reason == SkipReason.ChangedSince).Select(s => s.Path).Order());
        Assert.Empty(_places.WrittenRoots);
        Assert.Equal(baseline, _store.GetBaseline(_link));

        result = Run();

        Assert.Equal("333", _places[B]["copied"]!.Contents);
        Assert.Equal(
            [("appears", QuestionKind.TwoVersions), ("compared", QuestionKind.TwoVersions), ("removed", QuestionKind.EditedAndDeleted), ("target", QuestionKind.TwoVersions)],
            result.Questions.Select(q => (q.Path, q.Kind)).Order());
    }

    /// <summary>R-SCN-001.C5: a file that was moved online after the scan is not read, because that would download it.</summary>
    [Fact]
    public void AFileThatIsOnlineOnlySinceTheScanIsNotRead()
    {
        _places[A]["f"] = new("x", Noon);

        var result = Run(new AfterTheScan(() => _places.OnlineOnly[A] = ["f"]));

        Assert.Equal(new SkippedPath("f", SkipReason.ChangedSince), Assert.Single(result.Skipped));
        Assert.Empty(_places[B]);
    }

    /// <summary>R-SYN-003.TC-3 (C3): the others are copied, and the bad one is tried again.</summary>
    [Fact]
    public void OneFileThatCannotBeReadDoesNotStopTheOthers()
    {
        foreach (var n in Enumerable.Range(0, 10))
        {
            _places[A]["f" + n] = new("x", Noon);
        }

        _places.BeforeCopy = path =>
        {
            if (path == "f3")
            {
                throw new UnauthorizedAccessException();
            }
        };

        var result = Run();

        Assert.Equal((RunOutcome.CompleteWithSkips, 9), (result.Outcome, result.Copied));
        Assert.Equal(new SkippedPath("f3", SkipReason.CopyFailed), Assert.Single(result.Skipped));
        Assert.DoesNotContain(_store.GetBaseline(_link), e => e.Path == "f3");

        _places.BeforeCopy = null;
        Assert.Equal((RunOutcome.Complete, 1), (Run().Outcome, _places[B].Count - 9));
    }

    /// <summary>A side that is away is not an empty one.</summary>
    [Theory]
    [InlineData(A)]
    [InlineData(B)]
    public void ASideThatIsAwayEndsTheRun(string away)
    {
        _places[A]["f"] = new("x", Noon);
        Run();
        _places.Remove(away);

        Assert.Equal(RunOutcome.Failed, Run().Outcome);
        Assert.Single(_places.Scan(away == A ? B : A, default).Entries);
        Assert.Single(_store.GetBaseline(_link).Except([Matches.Root]));
    }

    /// <summary>R-CPY-001.C8 for a side that is to receive files.</summary>
    [Fact]
    public void ASideWithTooLittleRoomGetsNothing()
    {
        _places[A]["f"] = new("12345", Noon);

        var result = Run(room: new FakeRoom(() => new DriveRoom(3, 0)));

        Assert.Equal((RunOutcome.Failed, 2L), (result.Outcome, result.MissingBytes));
        Assert.Empty(_places.WrittenRoots);
    }

    /// <summary>R-RUN-001.TC-2 (C6): a large file that is new on one side waits, a small one does not, and a run that puts nothing off copies it.</summary>
    [Theory]
    [InlineData(A, B)]
    [InlineData(B, A)]
    public void OnlyTheLargeCopyIsPutOff(string from, string to)
    {
        _places[from]["film.mp4"] = new("film", Noon, 200L * 1024 * 1024);
        _places[from]["photo.jpg"] = new("photo", Noon, 1024 * 1024);

        var result = Run(putsOff: size => size > Scheduler.LargeCopy);

        Assert.Equal((RunOutcome.CompleteWithSkips, 1), (result.Outcome, result.Copied));
        Assert.Equal(new SkippedPath("film.mp4", SkipReason.SavesPower), Assert.Single(result.Skipped));
        Assert.Equal(["photo.jpg"], _places[to].Keys);

        result = Run();

        Assert.Equal((RunOutcome.Complete, 1), (result.Outcome, result.Copied));
        Assert.Equal(_places[from], _places[to]);
        Assert.Equal(["film.mp4", "photo.jpg"], _places[to].Keys);
    }

    /// <summary>TC-5 (C2, C3, C8, V1): 10,000 random cases, each with changes on both sides, then two runs.</summary>
    [Fact]
    public void RandomChangesNeverLoseAVersion()
    {
        var random = new Random(7);
        int questions = 0, removed = 0, skips = 0;
        for (var n = 0; n < 10_000; n++)
        {
            if (n % 10 == 0)
            {
                foreach (var side in (string[])[A, B])
                {
                    _places[side].Clear();
                    _places.OnlineOnly[side] = new(StringComparer.OrdinalIgnoreCase);
                }

                _store.RemoveFromBaseline(_link, [.. _store.GetBaseline(_link).Select(e => e.Path)]);
                _store.SaveBaseline(_link, [Matches.Root]);
            }

            for (var change = random.Next(1, 8); change > 0; change--)
            {
                Change(random, n);
            }

            foreach (var question in _store.GetQuestions().Where(_ => random.Next(3) == 0))
            {
                _store.AnswerQuestion(question.Id, (FileAnswer)random.Next(4));
            }

            _places.Aside.Clear();
            var waiting = _store.GetQuestions().Where(q => q.Answer is null).Select(q => q.Asked.Path).ToList();
            var before = Versions();
            var inQuestion = VersionsAt(waiting);
            var both = _places.Describe(A) + _places.Describe(B);

            var result = Run();
            if (result.Outcome == RunOutcome.Held)
            {
                Assert.Equal(both, _places.Describe(A) + _places.Describe(B)); // R-SAF-002.C4
                result = Run(agreed: result.Large);
            }

            // R-SAF-001.V1: without an answer, nothing changes a version in question.
            Assert.Equal(inQuestion, VersionsAt(waiting));

            var kept = _places.Aside.Select(f => (f.Root, f.Path.ToUpperInvariant(), f.File)).ToHashSet();
            Assert.All(before.Except(Versions()), lost => Assert.Contains(lost, kept));
            var open = result.Questions.Select(q => q.Path).Concat(result.Skipped.Select(s => s.Path)).ToList();
            AssertEqualApartFrom(open, n);
            Assert.Equal(open.Count == 0 ? RunOutcome.Complete : RunOutcome.CompleteWithSkips, result.Outcome);
            Assert.All(result.Skipped, s => Assert.True(s.Reason is SkipReason.OnlineOnly or SkipReason.FileAndFolder));

            var plan = Plan();
            Assert.Empty(plan.Steps); // files in question are not even read again
            Assert.Empty(plan.Agreed);
            Assert.Empty(plan.Forgotten);
            var again = Run();
            Assert.Equal((0, 0, 0), (again.Copied, again.Replaced, again.Removed));
            Assert.Equal(result.Questions.Select(q => (q.Path, q.Kind)).Order(), again.Questions.Select(q => (q.Path, q.Kind)).Order());

            questions += result.Questions.Count;
            skips += result.Skipped.Count;
            removed += result.Removed;
        }

        Assert.All([questions, removed, skips], count => Assert.InRange(count, 1000, int.MaxValue)); // it did try them all
    }

    private HashSet<(string Root, string Path, MemoryPlaces.StoredFile File)> Versions() =>
        [.. ((string[])[A, B]).SelectMany(r => _places[r].Where(p => p.Value is not null).Select(p => (r, p.Key.ToUpperInvariant(), p.Value!)))];

    private List<(string Root, string Path, MemoryPlaces.StoredFile File)> VersionsAt(List<string> paths) =>
        [.. Versions().Where(v => paths.Contains(v.Path, StringComparer.OrdinalIgnoreCase)).Order(Comparer<(string Root, string Path, MemoryPlaces.StoredFile File)>.Create(
            (one, other) => string.CompareOrdinal(one.Root + one.Path, other.Root + other.Path)))];

    // The clock of side B is 3 years behind, and each case is a day later.
    private void Change(Random random, int n)
    {
        var side = random.Next(2) == 0 ? A : B;
        RandomFolders.Change(_places, random, side, Noon.AddDays(n).AddYears(side == A ? 0 : -3));
    }

    /// <summary>Everything but what is open is on both sides, except for folders that hold something open.</summary>
    private void AssertEqualApartFrom(List<string> open, int n)
    {
        foreach (var (side, other) in ((string, string)[])[(A, B), (B, A)])
        {
            foreach (var (path, file) in _places[side])
            {
                if (open.Any(o => RandomFolders.IsAt(path, o) || (file is null && RandomFolders.IsAt(o, path))))
                {
                    continue;
                }

                Assert.True(_places[other].TryGetValue(path, out var same), $"{n}: {path} is only on {side}");
                Assert.Equal(file?.Contents, same?.Contents);
                Assert.Contains(_store.GetBaseline(_link), e => string.Equals(e.Path, path, StringComparison.OrdinalIgnoreCase) && e.IsFolder == file is null);
            }
        }
    }

    /// <summary>The first progress is reported when the plan is ready and nothing has been done.</summary>
    private sealed class AfterTheScan(Action change) : IProgress<RunProgress>
    {
        public void Report(RunProgress value)
        {
            if (value.Done == 0)
            {
                change();
            }
        }
    }
}
