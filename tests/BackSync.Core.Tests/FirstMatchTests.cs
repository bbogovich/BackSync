namespace BackSync.Core.Tests;

/// <summary>R-SYN-002: the first match of two folders, in memory. That it can end anywhere is in <see cref="SyncCutTests"/>.</summary>
public sealed class FirstMatchTests : IDisposable
{
    private const string A = "laptop:";
    private const string B = "nas:";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Papers", Noon, 30);

    private readonly MemoryPlaces _places = new();
    private readonly MemoryStore _store = new();
    private readonly Guid _link = Guid.NewGuid();
    private bool _isDone;

    public FirstMatchTests() => _ = (_places[A], _places[B]);

    public void Dispose() => _store.Dispose();

    private static MemoryPlaces.StoredFile File(string contents, double seconds = 0) => new(contents, Noon.AddSeconds(seconds));

    private RunResult Run(MatchAnswer? answer = null, string name = "NAS", FakeRoom? room = null, CancellationToken stop = default) =>
        new SyncEngine(_places, _places, room ?? new FakeRoom()).RunSync(
            A, B, _store, _link, Rule, new SyncMatch(_isDone, name, answer, done => _isDone = done), null, null, stop);

    /// <summary>Asks, checks that nothing was changed for it, and gives the choice.</summary>
    private RunResult Match(MatchChoice choice, string name = "NAS")
    {
        var shown = Show();
        return Run(new MatchAnswer(choice, shown), name);
    }

    private MatchComparison Show()
    {
        var writes = _places.WrittenRoots.Count;
        var result = Run();
        Assert.Equal((RunOutcome.Held, 0, 0, 0), (result.Outcome, result.Copied, result.Replaced, result.Removed));
        Assert.Equal(writes, _places.WrittenRoots.Count);
        Assert.False(_isDone);
        return result.Comparison!;
    }

    private string[] Files(string root) => [.. _places[root].Select(p => $"{p.Key}={p.Value?.Contents}")];

    /// <summary>TC-1 (C2, C3, C4).</summary>
    [Fact]
    public void TheComparisonCountsAndReadsOnlyWhatItMust()
    {
        foreach (var n in (string[])["1", "2", "3"])
        {
            _places[A]["same" + n] = File("s" + n);
            _places[B]["same" + n] = File("s" + n, 1e8);
        }

        _places[A]["a1"] = _places[A]["a2"] = _places[B]["b"] = File("x");
        _places[A]["other-size"] = File("long");
        _places[B]["other-size"] = File("longer", 9);
        _places[A]["other-contents"] = File("mine");
        _places[B]["other-contents"] = File("your", 9);

        var shown = Show();

        Assert.Equal((3, 2, 1, 2), (shown.Same.Count, shown.OnlyOnA.Count, shown.OnlyOnB.Count, shown.Different.Count));
        Assert.Equal(["other-contents", "same1", "same2", "same3"], _places.Read.Select(r => r.Path).Distinct().Order());

        // C2: recorded, not copied, and not read a second time.
        _places.Read.Clear();
        var result = Run(new MatchAnswer(MatchChoice.OneByOne, shown));
        Assert.Equal((3, 0, 2), (result.Copied, result.Replaced, result.Questions.Count));
        Assert.Empty(_places.Read);
        Assert.Contains(
            new BaselineEntry("same1", false, 2, Noon, 2, Noon.AddSeconds(1e8), "s1"), _store.GetBaseline(_link));
        Assert.True(_isDone);
    }

    /// <summary>C3: 2 seconds still count as the same time, and such files are not read, whatever they hold.</summary>
    [Fact]
    public void FilesOfTheSameSizeAndTimeAreNotRead()
    {
        _places[A]["f"] = File("mine");
        _places[B]["f"] = File("your", 2);

        Assert.Equal("f", Assert.Single(Show().Same).Path);
        Assert.Empty(_places.Read);
    }

    /// <summary>TC-2 (C1, C5 to C8), with a file on one side only beside the two that differ.</summary>
    [Theory]
    [InlineData(MatchChoice.Newer, "new-a=A,new-b=B2,only=x", "nas:new-a,laptop:new-b")]
    [InlineData(MatchChoice.First, "new-a=A,new-b=A2,only=x", "nas:new-a,nas:new-b")]
    [InlineData(MatchChoice.Second, "new-a=B,new-b=B2,only=x", "laptop:new-a,laptop:new-b")]
    [InlineData(MatchChoice.Both, "new-a=A,new-a (from NAS)=B,new-b=A2,new-b (from NAS)=B2,only=x", "nas:new-a,nas:new-b")]
    [InlineData(MatchChoice.OneByOne, null, "")]
    public void OneChoiceIsAppliedToAllFilesThatDiffer(MatchChoice choice, string? expected, string aside)
    {
        _places[A]["new-a"] = File("A", 100);
        _places[B]["new-a"] = File("B");
        _places[A]["new-b"] = File("A2");
        _places[B]["new-b"] = File("B2", 100);
        _places[A]["only"] = File("x");

        var result = Match(choice);

        Assert.Equal(expected?.Split(',') ?? ["new-a=A", "new-b=A2", "only=x"], Files(A));
        Assert.Equal(expected?.Split(',') ?? ["new-a=B", "new-b=B2", "only=x"], Files(B));
        Assert.Equal(aside.Split(',', StringSplitOptions.RemoveEmptyEntries), _places.Aside.Select(f => f.Root + f.Path));
        Assert.Equal(0, result.Removed);
        Assert.Equal(expected is null ? ["new-a", "new-b"] : [], result.Questions.Select(q => q.Path));
        Assert.Equal(expected is null ? RunOutcome.CompleteWithSkips : RunOutcome.Complete, result.Outcome);
        Assert.True(_isDone);

        // The next run asks the same and does nothing.
        var again = Run();
        Assert.Equal((result.Outcome, 0, 0, 0), (again.Outcome, again.Copied, again.Replaced, again.Removed));
        Assert.Equal(result.Questions.Count, again.Questions.Count);
    }

    /// <summary>TC-2, second part (C6).</summary>
    [Theory]
    [InlineData(2, false)]
    [InlineData(2.5, true)]
    public void WithoutANewerOneTheFileIsAQuestion(double seconds, bool isDecided)
    {
        _places[A]["f"] = File("mine");
        _places[B]["f"] = File("yours", seconds);

        var result = Match(MatchChoice.Newer);

        Assert.Equal(isDecided ? 0 : 1, result.Questions.Count);
        Assert.Equal(isDecided ? "f=yours" : "f=mine", Assert.Single(Files(A)));
        Assert.Equal("f=yours", Assert.Single(Files(B)));
    }

    /// <summary>TC-2, third part (C7).</summary>
    [Theory]
    [InlineData("Budget.xlsx", "NAS", "Budget (from NAS).xlsx")]
    [InlineData("Budget.xlsx", "NAS", "Budget (from NAS) 2.xlsx", "Budget (from NAS).xlsx")]
    [InlineData("Budget.xlsx", "NAS", "Budget (from NAS) 3.xlsx", "Budget (from NAS) 2.xlsx", "BUDGET (from nas).xlsx")]
    [InlineData("v1.2/README", "NAS", "v1.2/README (from NAS)")]
    [InlineData("v1.2/.config", "NAS", "v1.2/.config (from NAS)")]
    [InlineData("f.txt", "Disk: E/F", "f (from Disk- E-F).txt")]
    public void KeepingBothFindsAFreeName(string path, string place, string expected, params string[] taken)
    {
        foreach (var side in (string[])[A, B])
        {
            _ = path.Contains('/', StringComparison.Ordinal) ? _places[side]["v1.2"] = null : null;
            _places[side][path] = File("from " + side);
        }

        foreach (var (name, side) in taken.Zip([A, B]))
        {
            _places[side][name] = File("taken");
        }

        Assert.Equal(RunOutcome.Complete, Match(MatchChoice.Both, place).Outcome);

        Assert.All((string[])[A, B], side =>
        {
            Assert.Equal("from " + A, _places[side][path]!.Contents);
            Assert.Equal("from " + B, _places[side][expected]!.Contents);
            Assert.All(taken, name => Assert.Equal("taken", _places[side][name]!.Contents));
        });
    }

    /// <summary>"Both" needs room for the second version too: without it nothing is copied (R-CPY-001.C8), and the match is not done.</summary>
    [Theory]
    [InlineData(8, RunOutcome.Failed)] // side B takes "yours" a second time, and "mine": 9
    [InlineData(9, RunOutcome.Complete)]
    public void KeepingBothNeedsRoomForBoth(long free, RunOutcome expected)
    {
        _places[A]["f"] = File("mine");
        _places[B]["f"] = File("yours");
        var shown = Show();

        var result = Run(new MatchAnswer(MatchChoice.Both, shown), room: new FakeRoom(() => new DriveRoom(free, 0)));

        Assert.Equal((expected, expected == RunOutcome.Complete), (result.Outcome, _isDone));
        Assert.Equal(expected == RunOutcome.Failed ? ["f=mine"] : ["f=mine", "f (from NAS)=yours"], Files(A));
        Assert.Equal(expected == RunOutcome.Failed ? ["f=yours"] : ["f=mine", "f (from NAS)=yours"], Files(B));
    }

    /// <summary>"Both", when one of its three copies fails: both versions are still there, and nothing replaced the second one early.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void KeepingBothThatFailsHalfwayLosesNothing(int failing)
    {
        _places[A]["f"] = File("mine");
        _places[B]["f"] = File("yours");
        var shown = Show();
        var copies = 0;
        _places.BeforeCopy = _ =>
        {
            if (++copies == failing)
            {
                throw new IOException("The copy fails.");
            }
        };

        var result = Run(new MatchAnswer(MatchChoice.Both, shown));

        Assert.Equal(new SkippedPath("f", SkipReason.CopyFailed), Assert.Single(result.Skipped));
        Assert.Equal(("mine", "yours"), (_places[A]["f"]!.Contents, _places[B]["f"]!.Contents));
        Assert.Empty(_places.Aside);

        // The next run brings the new name to both sides, and asks about the file.
        _places.BeforeCopy = null;
        result = Run();
        Assert.Equal((0, 0), (result.Replaced, result.Removed));
        Assert.Equal("f", Assert.Single(result.Questions).Path);
        Assert.Equal(failing > 1, _places[A].ContainsKey("f (from NAS)"));
        Assert.Equal(failing > 1, _places[B].ContainsKey("f (from NAS)"));
    }

    /// <summary>A name that a scan skipped is taken too, although nothing is known of the file.</summary>
    [Fact]
    public void ASkippedFileKeepsItsName()
    {
        _places[A]["f"] = File("mine");
        _places[B]["f"] = File("yours");
        _places[B]["f (from NAS)"] = File("online");
        _places.OnlineOnly[B] = ["f (from NAS)"];

        Match(MatchChoice.Both);

        Assert.Equal(["f=mine", "f (from NAS) 2=yours"], Files(A));
        Assert.Equal(["f=mine", "f (from NAS)=online", "f (from NAS) 2=yours"], Files(B));
    }

    /// <summary>TC-3 (C9): what is missing on one side was perhaps deleted, but nothing says so any more.</summary>
    [Fact]
    public void ALostBaselineNeedsAFirstMatchAgain()
    {
        _places[A]["f"] = _places[A]["g"] = _places[A]["h"] = File("x");
        Assert.Equal(RunOutcome.Complete, Run().Outcome); // one side is empty, so there is nothing to ask
        Assert.True(_isDone);
        _places[B].Remove("g");
        _store.RemoveFromBaseline(_link, [.. _store.GetBaseline(_link).Select(e => e.Path)]);

        var shown = Show();
        Assert.Equal((2, 1, 0, 0), (shown.Same.Count, shown.OnlyOnA.Count, shown.OnlyOnB.Count, shown.Different.Count));

        var result = Run(new MatchAnswer(MatchChoice.Newer, shown));
        Assert.Equal((RunOutcome.Complete, 1, 0), (result.Outcome, result.Copied, result.Removed));
        Assert.Equal(3, _places[B].Count);

        // After that a deletion is one again.
        _places[B].Remove("g");
        Assert.Equal((RunOutcome.Complete, 1), (Run().Outcome, 3 - _places[A].Count));
    }

    /// <summary>C9: only what is lost counts as lost. A link may have agreed on nothing.</summary>
    [Fact]
    public void AMatchThatAgreedOnNothingIsNotRepeated()
    {
        Assert.Equal(RunOutcome.Complete, Run().Outcome);
        _places[A]["f"] = File("mine");
        _places[B]["f"] = File("yours");

        Assert.Equal((RunOutcome.CompleteWithSkips, 1), (Run().Outcome, Run().Questions.Count));
    }

    /// <summary>C1: a baseline of an earlier match or of one that was cut off allows no removal.</summary>
    [Fact]
    public void WhileTheMatchIsNotDoneTheBaselineIsNotBelieved()
    {
        _places[A]["f"] = _places[A]["g"] = _places[A]["gone"] = File("x");
        Run();
        _isDone = false;
        _places[A].Remove("f");
        _places[B].Remove("g");
        _places[A].Remove("gone");
        _places[B].Remove("gone");

        var result = Match(MatchChoice.First);

        Assert.Equal((RunOutcome.Complete, 2, 0), (result.Outcome, result.Copied, result.Removed));
        Assert.Equal(["f=x", "g=x"], Files(A));
        Assert.Equal(Files(A), Files(B));
        Assert.Equal(["", "f", "g"], _store.GetBaseline(_link).Select(e => e.Path));
    }

    /// <summary>C1: stopped after each number of copies; then deleted on one side, and matched to the end.</summary>
    [Fact]
    public void AStoppedMatchIsNotCompleted()
    {
        foreach (var n in Enumerable.Range(0, 5))
        {
            _places[A]["a" + n] = _places[B]["b" + n] = File("x");
        }

        using var stop = new CancellationTokenSource();
        var copies = 0;
        _places.BeforeCopy = _ =>
        {
            if (++copies == 6)
            {
                stop.Cancel();
            }
        };
        var result = Run(new MatchAnswer(MatchChoice.Newer, Show()), stop: stop.Token);
        Assert.Equal((RunOutcome.Stopped, 5, false), (result.Outcome, result.Copied, _isDone));

        _places.BeforeCopy = null;
        _places[A].Remove("a0"); // it was copied to B already
        result = Match(MatchChoice.Newer);
        Assert.Equal((RunOutcome.Complete, 0), (result.Outcome, result.Removed));
        Assert.Equal(10, _places[A].Count);
        Assert.Equal(Files(A), Files(B));
    }

    /// <summary>The choice is about the versions that were shown: one that was changed since is not overwritten by it.</summary>
    [Theory]
    [InlineData(A)]
    [InlineData(B)]
    public void AVersionThatWasNotShownBecomesAQuestion(string side)
    {
        _places[A]["f"] = _places[A]["g"] = File("mine", 50);
        _places[B]["f"] = _places[B]["g"] = File("yours");
        var shown = Show();
        _places[side]["f"] = File("changed", 100);
        _places[A]["new"] = File("mine", 50);
        _places[B]["new"] = File("yours");

        var result = Run(new MatchAnswer(MatchChoice.First, shown));

        Assert.Equal(["f", "new"], result.Questions.Select(q => q.Path));
        Assert.Equal((B, "g"), (Assert.Single(_places.Aside).Root, _places.Aside[0].Path));
        Assert.Equal("changed", _places[side]["f"]!.Contents);
    }

    /// <summary>A file on one side that is a folder on the other has no newer version; nothing in it is touched.</summary>
    [Fact]
    public void AFileAndAFolderStayAQuestionWithAnyChoice()
    {
        _places[A]["x"] = File("file");
        _places[B]["x"] = null;
        _places[B]["x/f"] = File("inside");

        var result = Match(MatchChoice.Both);

        Assert.Equal("x", Assert.Single(result.Questions).Path);
        Assert.Equal((0, 0), (result.Copied, result.Replaced));
    }

    /// <summary>V1: a task that keeps nothing still keeps what the first match replaces, as the dialog promises (DLG-SETUP-04.E3).</summary>
    [Fact]
    public void WhatTheMatchReplacesIsKeptThirtyDaysAtLeast()
    {
        _places[A]["f"] = File("mine");
        _places[B]["f"] = File("yours");
        var shown = Show();

        new SyncEngine(_places, _places, new FakeRoom()).RunSync(
            A, B, _store, _link, Rule with { KeepDays = 0 },
            new SyncMatch(false, "NAS", new MatchAnswer(MatchChoice.First, shown), _ => { }), null, null, default);

        Assert.Equal(30, Assert.Single(_places.Rules)!.KeepDays);
    }

    /// <summary>C1, C4: a folder that could not be read is not taken for empty, nor by the runs that follow.</summary>
    [Theory]
    [InlineData(A)]
    [InlineData(B)]
    public void WhatCouldNotBeReadIsNeitherCountedNorTouched(string side)
    {
        foreach (var root in (string[])[A, B])
        {
            _places[root]["d"] = null;
            _places[root]["d/same"] = File("same");
            _places[root]["d/differs"] = File("on " + root);
            _places[root]["d/only on " + root.TrimEnd(':')] = File("x");
            _places[root]["f"] = File("f of " + root);
        }

        var before = (Files(A), Files(B));
        _places.OnlineOnly[side] = ["d", .. _places[side].Keys.Where(p => p.StartsWith("d/", StringComparison.Ordinal))];
        var shown = Show();
        Assert.Equal((0, 0, 0), (shown.Same.Count, shown.OnlyOnA.Count, shown.OnlyOnB.Count));
        Assert.Equal("f", Assert.Single(shown.Different).Path);
        Assert.Contains(shown.Skipped, s => s.Path == "d");

        var result = Run(new MatchAnswer(MatchChoice.First, shown));
        Assert.Equal((RunOutcome.CompleteWithSkips, 0, 1, 0), (result.Outcome, result.Copied, result.Replaced, result.Removed));
        Assert.Equal(before.Item1, Files(A));
        Assert.Equal(before.Item2.Where(f => f[0] == 'd'), Files(B).Where(f => f[0] == 'd'));

        _places.OnlineOnly.Clear();
        result = Run();
        Assert.Equal((2, 0, 0), (result.Copied, result.Replaced, result.Removed));
        Assert.Equal("d/differs", Assert.Single(result.Questions).Path);
    }

    /// <summary>C1, C5, V1: random folders with files that cannot be read, a random choice, and a stop somewhere in half of them.</summary>
    [Fact]
    public void RandomMatchesNeverLoseAVersion()
    {
        var random = new Random(17);

        // Files of the same size and time are taken for equal (C3), so here they are.
        MemoryPlaces.StoredFile RandomFile()
        {
            var letter = random.Next(3);
            return File(new string((char)('a' + letter), random.Next(1, 3)), (random.Next(4) * 1000) + (letter * 10));
        }

        string[] names = ["f", "F (from NAS)", "g", "d", "d/f", "d/f (from NAS)", "d/g", "d/e", "d/e/f", "x", "x/f"];
        int stopped = 0, replaced = 0, questions = 0, skips = 0;
        for (var n = 0; n < 5_000; n++)
        {
            _isDone = false;
            foreach (var side in (string[])[A, B])
            {
                _places[side].Clear();
                _places.OnlineOnly[side] = new(StringComparer.OrdinalIgnoreCase);
                foreach (var name in names.Where(_ => random.Next(3) > 0))
                {
                    var above = name.LastIndexOf('/') is > 0 and var end ? name[..end] : null;
                    if (above is null || (_places[side].TryGetValue(above, out var folder) && folder is null))
                    {
                        _places[side][name] = name is "d" or "d/e" || (name == "x" && random.Next(2) == 0)
                            ? null
                            : RandomFile();
                        _ = _places[side][name] is not null && random.Next(12) == 0 && _places.OnlineOnly[side].Add(name);
                    }
                }
            }

            _places.Aside.Clear();
            var before = Contents();
            var untouched = ((string[])[A, B]).SelectMany(s => _places.OnlineOnly[s].Select(p => (s, p, _places[s][p]))).ToList();
            var choice = (MatchChoice)random.Next(5);
            using var stop = new CancellationTokenSource();
            var left = random.Next(8);
            _places.BeforeCopy = _ =>
            {
                if (left-- == 0)
                {
                    stop.Cancel();
                }
            };
            var result = Run(stop: stop.Token);
            while (!_isDone)
            {
                Assert.Equal(0, result.Removed);
                Assert.True(result.Outcome is RunOutcome.Held or RunOutcome.Stopped, $"{n}: {result.Outcome}");
                stopped += result.Outcome == RunOutcome.Stopped ? 1 : 0;
                _places.BeforeCopy = result.Outcome == RunOutcome.Stopped ? null : _places.BeforeCopy;
                result = Run(
                    result.Comparison is { } shown ? new MatchAnswer(choice, shown) : null,
                    stop: _places.BeforeCopy is null ? default : stop.Token);
            }

            Assert.Equal(0, result.Removed);
            Assert.Subset(Contents(), before);
            Assert.All(untouched, u => Assert.Equal(u.Item3, _places[u.s][u.p]));
            var open = result.Questions.Select(q => q.Path).Concat(result.Skipped.Select(s => s.Path)).ToList();
            Assert.Equal(Agreed(A, open), Agreed(B, open));
            replaced += result.Replaced;
            questions += result.Questions.Count;
            skips += result.Skipped.Count;
        }

        Assert.All([stopped, replaced, questions, skips], count => Assert.InRange(count, 500, int.MaxValue));
    }

    private HashSet<string> Contents() =>
        [.. ((string[])[A, B]).SelectMany(s => _places[s].Values).OfType<MemoryPlaces.StoredFile>()
            .Concat(_places.Aside.Select(f => f.File)).Select(f => f.Contents)];

    private string[] Agreed(string side, List<string> open) =>
    [
        .. _places[side].Where(p => p.Value is not null
                && !open.Any(o => p.Key.Equals(o, StringComparison.OrdinalIgnoreCase) || p.Key.StartsWith(o + "/", StringComparison.OrdinalIgnoreCase)))
            .Select(p => $"{p.Key.ToUpperInvariant()}={p.Value!.Contents}"),
    ];
}
