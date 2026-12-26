namespace BackSync.Core.Tests;

/// <summary>R-PLC-003.TC-4 (C8, V1): a run that loses a place stops, and forgets nothing.</summary>
public sealed class LostPlaceTests : IDisposable
{
    private const string A = "laptop:";
    private const string B = "nas:";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    private static readonly SetAsideRule Rule = new(Guid.NewGuid(), "Papers", Noon, 30);

    private readonly MemoryPlaces _places = new();
    private readonly MemoryStore _store = new();
    private readonly Guid _link = Guid.NewGuid();

    public LostPlaceTests()
    {
        _ = (_places[A], _places[B]);
        _store.SaveBaseline(_link, [Matches.Root]);
    }

    public void Dispose() => _store.Dispose();

    private RunResult Run(bool twoWay, IProgress<RunProgress>? progress = null)
    {
        var engine = new SyncEngine(_places, _places, new FakeRoom());
        return twoWay
            ? engine.RunSync(A, B, _store, _link, Rule, Matches.Done, null, progress, default)
            : engine.RunBackup(A, B, _store, _link, Rule, null, null, progress, default);
    }

    [Theory]
    [InlineData(true, B)]
    [InlineData(true, A)]
    [InlineData(false, B)]
    [InlineData(false, A)]
    public void ARunThatLosesAPlaceStopsAndKeepsWhatItHasAgreed(bool twoWay, string lost)
    {
        AddFiles();
        var copies = 0;
        _places.BeforeCopy = _ =>
        {
            if (++copies == 41)
            {
                _places.Remove(lost);
            }
        };

        var result = Run(twoWay);

        Assert.Equal((RunOutcome.Stopped, 40), (result.Outcome, result.Copied));
        Assert.Empty(result.Skipped);
        Assert.Equal(41, copies);
        Assert.Equal(40, _store.GetBaseline(_link).Except([Matches.Root]).Count());
    }

    /// <summary>A file that was deleted is not removed on the other side any more once its own side is gone.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NothingIsRemovedAfterAPlaceIsLost(bool twoWay)
    {
        AddFiles();
        Assert.Equal(RunOutcome.Complete, Run(twoWay).Outcome);
        _places[A].Remove("f000");
        _places[A].Remove("f001");

        // The first report comes after the scans and before the first step.
        var result = Run(twoWay, new Reports(() => _places.Remove(A)));

        Assert.Equal((RunOutcome.Stopped, 0), (result.Outcome, result.Removed));
        Assert.Equal(100, _places[B].Count);
        Assert.Equal(100, _store.GetBaseline(_link).Except([Matches.Root]).Count());
    }

    /// <summary>A file that cannot be copied while both places are there is skipped, as before.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneFileThatFailsDoesNotStopTheRun(bool twoWay)
    {
        AddFiles();
        _places.BeforeCopy = path => _ = path == "f040" ? throw new IOException() : path;

        var result = Run(twoWay);

        Assert.Equal((RunOutcome.CompleteWithSkips, 99), (result.Outcome, result.Copied));
        Assert.Equal("f040", Assert.Single(result.Skipped).Path);
    }

    private void AddFiles()
    {
        for (var i = 0; i < 100; i++)
        {
            _places[A][$"f{i:000}"] = new("text", Noon);
        }
    }

    private sealed class Reports(Action first) : IProgress<RunProgress>
    {
        private Action? _first = first;

        public void Report(RunProgress value)
        {
            _first?.Invoke();
            _first = null;
        }
    }
}
