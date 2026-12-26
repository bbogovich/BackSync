namespace BackSync.Core.Tests;

/// <summary>R-CPY-001.TC-3 (C4): files in use are tried again after 1, 5 and 15 minutes.</summary>
public class InUseRetriesTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly RunResult InUse = new(RunOutcome.CompleteWithSkips, 0, 0, [new("a", SkipReason.InUse)]);

    private readonly FakeTime _time = new(Noon);
    private readonly List<double> _tried = [];

    private InUseRetries Create(Func<int, RunResult> result)
    {
        InUseRetries? retries = null;
        retries = new InUseRetries(_time, () =>
        {
            _tried.Add((_time.GetUtcNow() - Noon).TotalMinutes);
            retries!.RunEnded(result(_tried.Count));
        });
        return retries;
    }

    [Fact]
    public void TheyAreTriedAgainAtTheStatedTimesAndNoMore()
    {
        using var retries = Create(_ => InUse);

        retries.RunRequested();
        retries.RunEnded(InUse);
        _time.Advance(TimeSpan.FromHours(3));

        Assert.Equal([1, 5, 15], _tried);
    }

    [Fact]
    public void OnceTheyAreCopiedNothingIsTriedAgain()
    {
        using var retries = Create(n => n == 2 ? new(RunOutcome.Complete, 1, 0, []) : InUse);

        retries.RunRequested();
        retries.RunEnded(InUse);
        _time.Advance(TimeSpan.FromHours(3));

        Assert.Equal([1, 5], _tried);
    }

    [Fact]
    public void OtherSkippedFilesAreNotTriedAgain()
    {
        using var retries = Create(_ => InUse);

        retries.RunRequested();
        retries.RunEnded(new(RunOutcome.CompleteWithSkips, 0, 0, [new("a", SkipReason.Link)]));
        retries.RunEnded(null);
        _time.Advance(TimeSpan.FromHours(3));

        Assert.Empty(_tried);
    }

    [Fact]
    public void ARunThatIsAskedForStartsTheTimesAnew()
    {
        using var retries = Create(_ => InUse);
        retries.RunRequested();
        retries.RunEnded(InUse);
        _time.Advance(TimeSpan.FromMinutes(3));

        retries.RunRequested();
        retries.RunEnded(InUse);
        _time.Advance(TimeSpan.FromHours(3));

        Assert.Equal([1, 4, 8, 18], _tried);
    }
}
