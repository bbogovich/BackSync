namespace BackSync.Core.Tests;

public sealed class SyncEngineTests : IDisposable
{
    private const string Original = "nas:";
    private const string Backup = "drive:";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Photos", Noon, 30);

    private static readonly Guid Link = Guid.NewGuid();

    private readonly MemoryPlaces _places = new();
    private readonly MemoryStore _store = new();
    private int _matched;

    public SyncEngineTests() => _ = _places[Backup];

    public void Dispose() => _store.Dispose();

    private RunResult Run(IReadOnlyList<LargeChange>? agreed = null, CancellationToken cancellationToken = default) =>
        new SyncEngine(_places, _places, new FakeRoom()).RunBackup(Original, Backup, _store, Link, Rule, null, agreed, null, cancellationToken);

    private RunResult RunFirst(HeldChanges? agreed = null) => new SyncEngine(_places, _places, new FakeRoom()).RunBackup(
        Original, Backup, _store, Link, Rule, new FirstMatch(agreed, () => _matched++), null, null, default);

    /// <summary>R-BAK-001.TC-2: 1,000 random runs only read the original.</summary>
    [Fact]
    public void RandomRunsNeverWriteToTheOriginal()
    {
        var random = new Random(2);
        _ = _places[Original];

        for (var run = 0; run < 1000; run++)
        {
            for (var change = 0; change < 4; change++)
            {
                var place = random.Next(4) == 0 ? _places[Backup] : _places[Original];
                var path = string.Join('/', Enumerable.Range(0, random.Next(1, 4)).Select(_ => "n" + random.Next(5)));
                Clear(place, path);
                if (random.Next(4) > 0)
                {
                    for (var end = path.IndexOf('/'); end > 0; end = path.IndexOf('/', end + 1))
                    {
                        place[path[..end]] = null; // a file of this name becomes a folder
                    }

                    place[path] = random.Next(5) == 0
                        ? null
                        : new(new string((char)('a' + random.Next(26)), random.Next(1, 9)), Noon.AddMinutes(random.Next(100_000)));
                }
            }

            var before = _places.Describe(Original);
            var backup = _places.Describe(Backup);
            var result = Run();
            if (result.Outcome == RunOutcome.Held)
            {
                Assert.Equal((before, backup), (_places.Describe(Original), _places.Describe(Backup)));
                result = Run(result.Large);
            }

            Assert.Equal(RunOutcome.Complete, result.Outcome);
            Assert.Equal(before, _places.Describe(Original));
            Assert.Equal(before, _places.Describe(Backup));
            var again = Run();
            Assert.Equal(0, again.Copied + again.Replaced + again.Removed);
        }

        Assert.NotEmpty(_places.WrittenRoots);
        Assert.DoesNotContain(Original, _places.WrittenRoots);

        static void Clear(SortedDictionary<string, MemoryPlaces.StoredFile?> place, string path)
        {
            foreach (var each in place.Keys.Where(k => k == path || k.StartsWith(path + "/", StringComparison.Ordinal)).ToList())
            {
                place.Remove(each);
            }
        }
    }

    /// <summary>R-BAK-001.TC-3, second part: a fake NAS to a fake drive writes nowhere else.</summary>
    [Fact]
    public void NasToDriveWritesOnlyToTheDrive()
    {
        _places[Original]["photos"] = null;
        _places[Original]["photos/a.jpg"] = new("picture", Noon);

        Assert.Equal(1, Run().Copied);
        Assert.All(_places.WrittenRoots, root => Assert.Equal(Backup, root));
        Assert.Equal(_places.Describe(Original), _places.Describe(Backup));
    }

    private static MemoryPlaces.StoredFile Text(string contents, int hours = 0) => new(contents, Noon.AddHours(hours));

    /// <summary>R-BAK-001.TC-3, first part (C7): the first run into a folder that holds files asks, and changes nothing.</summary>
    [Fact]
    public void TheFirstRunAsksBeforeItReplacesOrRemovesFiles()
    {
        _places[Original]["same"] = Text("equal", 5);
        _places[Original]["other"] = Text("new");
        _places[Original]["more"] = Text("more");
        _places[Backup]["same"] = Text("equal");
        _places[Backup]["other"] = Text("older");
        _places[Backup]["extra"] = Text("extra");
        var before = _places.Describe(Backup);

        var result = RunFirst();

        Assert.Equal(RunOutcome.Held, result.Outcome);
        Assert.Equal((2, "other", "extra"), (result.Held!.Count, result.Held.Replaced.Single().Path, result.Held.Removed.Single().Path));
        Assert.Equal(before, _places.Describe(Backup));
        Assert.Empty(_places.WrittenRoots);
        Assert.Empty(_store.GetBaseline(Link));
        Assert.Equal(0, _matched);

        _places.Read.Clear();
        var agreed = RunFirst(result.Held);

        Assert.Equal((RunOutcome.Complete, 1, 1, 1), (agreed.Outcome, agreed.Copied, agreed.Replaced, agreed.Removed));
        Assert.Equal(_places.Describe(Original), _places.Describe(Backup));
        Assert.Equal(["extra", "other"], _places.Aside.Select(a => a.Path).Order());
        Assert.Equal(["more", "other", "same"], _store.GetBaseline(Link).Select(e => e.Path));
        Assert.Empty(_places.Read); // compared once, not again after the answer
        Assert.Equal(1, _matched);
    }

    /// <summary>C7: the answer is for the files it was given for.</summary>
    [Fact]
    public void AFileThatIsNotPartOfTheAnswerIsAskedAbout()
    {
        _ = _places[Original];
        _places[Backup]["extra"] = Text("extra");
        var held = RunFirst().Held!;
        _places[Backup]["extra"] = Text("edited", 1);

        var again = RunFirst(held);

        Assert.Equal((RunOutcome.Held, 1), (again.Outcome, again.Held!.Count));
        Assert.Equal(RunOutcome.Complete, RunFirst(again.Held).Outcome);
        Assert.Empty(_places[Backup]);
    }

    [Fact]
    public void TheFirstRunIntoEqualFilesAsksNothing()
    {
        _places[Original]["a"] = Text("equal", 5);
        _places[Backup]["a"] = Text("equal");

        Assert.Equal((RunOutcome.Complete, 0, 0), (RunFirst().Outcome, _places.Aside.Count, _places.WrittenRoots.Count(r => r == Original)));
        Assert.Equal(_places.Describe(Original), _places.Describe(Backup));
        Assert.Equal(1, _matched);
    }

    /// <summary>R-SYN-003.C5: a first run that ends anywhere is finished by the next, and no file is lost.</summary>
    [Fact]
    public void AFirstRunThatIsCutOffIsFinishedByTheNext()
    {
        for (var cut = 0; ; cut++)
        {
            _places[Original].Clear();
            _places[Backup].Clear();
            _places.Aside.Clear();
            _store.RemoveFromBaseline(Link, [.. _store.GetBaseline(Link).Select(e => e.Path)]);
            _matched = 0;
            _places[Original]["same"] = Text("equal", 5);
            _places[Original]["other"] = _places[Original]["place"] = _places[Original]["more"] = Text("new");
            _places[Backup]["same"] = Text("equal");
            _places[Backup]["other"] = _places[Backup]["extra"] = Text("older");
            _places[Backup]["place"] = null;
            _places[Backup]["place/in"] = Text("older");
            var held = RunFirst().Held;
            var left = cut;
            _store.BeforeWrite = () =>
            {
                if (left-- == 0)
                {
                    throw new InvalidOperationException("cut off");
                }
            };
            var wasCut = false;
            try
            {
                _ = RunFirst(held);
            }
            catch (InvalidOperationException)
            {
                wasCut = true;
            }

            _store.BeforeWrite = null;
            Assert.Equal(RunOutcome.Complete, (_matched > 0 ? Run() : RunFirst(held)).Outcome);

            Assert.Equal(_places.Describe(Original), _places.Describe(Backup));
            Assert.Equal(["extra", "other", "place/in"], _places.Aside.Select(a => a.Path).Order());
            if (!wasCut)
            {
                Assert.True(cut > 5);
                return;
            }
        }
    }

    /// <summary>R-SYN-003.C1: what changed since the scan is left for the next run.</summary>
    [Fact]
    public void AFileThatChangesDuringTheRunIsLeftForTheNext()
    {
        _places[Original]["a"] = Text("a");
        _places[Backup]["b"] = Text("b");
        _places[Backup]["c"] = Text("c");
        _places.BeforeCopy = _ =>
        {
            _places[Original]["b"] = Text("back", 1);
            _places[Backup]["c"] = Text("edited", 1);
        };

        var result = Run();

        Assert.Equal([new("b", SkipReason.ChangedSince), new("c", SkipReason.ChangedSince)], result.Skipped);
        Assert.Equal(["a", "b", "c"], _places[Backup].Keys);
        Assert.Equal((1, 1), (Run().Replaced, _places.Aside.Count(a => a.Path == "c")));
        Assert.Equal(_places.Describe(Original), _places.Describe(Backup));
    }

    [Fact]
    public void AFileThatIsOnlineOnlySinceTheScanIsNotCopied()
    {
        _places[Original]["a"] = _places[Original]["b"] = Text("newer");
        _places[Backup]["b"] = Text("old");
        _places.BeforeCopy = _ => _places.OnlineOnly[Original] = ["b"];

        Assert.Equal([new("b", SkipReason.ChangedSince)], Run().Skipped);
        Assert.Empty(_places.Aside);

        _places.OnlineOnly.Clear();
        _places.BeforeCopy = null;
        Assert.Equal(1, Run().Replaced);
    }

    [Fact]
    public void AMissingOriginalFailsAndWritesNothing()
    {
        Assert.Equal(RunOutcome.Failed, Run().Outcome);
        Assert.Empty(_places.WrittenRoots);
    }

    /// <summary>R-PLC-001.C4: a backup that is missing is away; it is not made anew.</summary>
    [Fact]
    public void AMissingBackupFailsAndIsNotMade()
    {
        _places[Original]["a"] = new("x", Noon);
        _places.Remove(Backup);

        Assert.Equal(RunOutcome.Failed, Run().Outcome);
        Assert.Empty(_places.WrittenRoots);
    }

    [Fact]
    public void OneFailureDoesNotStopTheOthers()
    {
        _places[Original]["a"] = _places[Original]["b"] = _places[Original]["c"] = new("x", Noon);
        _places.BeforeCopy = path =>
        {
            if (path == "b")
            {
                throw new IOException("refused");
            }
        };

        var result = Run();

        Assert.Equal(RunOutcome.CompleteWithSkips, result.Outcome);
        Assert.Equal(2, result.Copied);
        Assert.Equal(new SkippedPath("b", SkipReason.CopyFailed), Assert.Single(result.Skipped));
    }

    [Fact]
    public void StoppingEndsBetweenFiles()
    {
        using var stop = new CancellationTokenSource();
        _places[Original]["a"] = _places[Original]["b"] = _places[Original]["c"] = new("x", Noon);
        _places.BeforeCopy = path =>
        {
            if (path == "b")
            {
                stop.Cancel();
            }
        };

        var result = Run(cancellationToken: stop.Token);

        Assert.Equal(RunOutcome.Stopped, result.Outcome);
        Assert.Equal(["a"], _places[Backup].Keys);
    }

    [Fact]
    public void ProgressCountsFiles()
    {
        _places[Original]["d"] = null;
        _places[Original]["d/a"] = _places[Original]["d/b"] = new("x", Noon);
        var seen = new Recorder();

        new SyncEngine(_places, _places, new FakeRoom()).RunBackup(Original, Backup, _store, Link, Rule, null, null, seen, default);

        Assert.Equal(
            [new(0, 2, 0, 2), new(0, 2, 0, 2, "d/a"), new(1, 2, 1, 2), new(1, 2, 1, 2, "d/b"), new(2, 2, 2, 2)], seen.Values);
    }

    [Fact]
    public void TheEngineReferencesNoWindowsOrInterfaceAssembly()
    {
        string[] forbidden = ["PresentationCore", "PresentationFramework", "WindowsBase", "System.Windows.Forms", "BackSync.Windows"];

        Assert.DoesNotContain(typeof(SyncEngine).Assembly.GetReferencedAssemblies(), a => forbidden.Contains(a.Name));
    }

    private sealed class Recorder : IProgress<RunProgress>
    {
        public List<RunProgress> Values { get; } = [];

        public void Report(RunProgress value) => Values.Add(value);
    }
}
