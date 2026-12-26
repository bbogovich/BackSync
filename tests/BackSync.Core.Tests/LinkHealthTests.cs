namespace BackSync.Core.Tests;

public class LinkHealthTests
{
    private static readonly DateTime Now = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>A link of a week's reminder with a success an hour ago.</summary>
    private static readonly LinkFacts Well = new(Now.AddDays(-100), 7)
    {
        LastSuccessUtc = Now.AddHours(-1), LastRun = Ended(RunOutcome.Complete),
    };

    /// <summary>What makes each status apply, whatever else does.</summary>
    private static readonly Dictionary<LinkStatus, Func<LinkFacts, LinkFacts>> Causes = new()
    {
        [LinkStatus.Problem] = l => l with { LastRun = Ended(RunOutcome.Failed) },
        [LinkStatus.NeedsYou] = l => l with { LastRun = Ended(RunOutcome.Held) },
        [LinkStatus.NoBackupYet] = l => l with { LastSuccessUtc = null, LastRun = null, CreatedUtc = Now.AddDays(-1) },
        [LinkStatus.Late] = l => l with { LastSuccessUtc = Now.AddDays(-8) },
        [LinkStatus.UpToDateExcept] = l => l with { LastRun = Ended(RunOutcome.CompleteWithSkips) },
        [LinkStatus.Working] = l => l with { IsRunning = true },
        [LinkStatus.Paused] = l => l with { IsPaused = true },
        [LinkStatus.Away] = l => l with { Away = [new("/backup")] },
        [LinkStatus.UpToDate] = l => l,
    };

    /// <summary>R-HLT-001.TC-1 (C1): one arrangement for each status of ST-1.</summary>
    [Fact]
    public void EveryStatusHasAnArrangement()
    {
        Assert.Equal(Enum.GetValues<LinkStatus>(), Causes.Keys);
        Assert.All(Causes, c => Assert.Equal(c.Key, LinkHealth.StatusOf(c.Value(Well), Now)));
    }

    /// <summary>ST-1.S4: a drive that only the user can tell apart needs the user, but not while a run is going on.</summary>
    [Fact]
    public void AnUnsureDriveNeedsTheUser()
    {
        var unsure = Well with { Away = [new("/backup", PlaceState.Unsure)] };

        Assert.Equal(LinkStatus.NeedsYou, LinkHealth.StatusOf(unsure, Now));
        Assert.Equal(LinkStatus.Working, LinkHealth.StatusOf(unsure with { IsRunning = true }, Now));
        Assert.Equal(LinkStatus.Away, LinkHealth.StatusOf(Well with { Away = [new("/backup", PlaceState.Locked)] }, Now));
    }

    /// <summary>R-HLT-001.TC-1 (C1): of two statuses that apply together, the one that ST-1.V1 names first is shown.</summary>
    [Fact]
    public void OfTwoStatusesTheMoreSeriousIsShown()
    {
        // The pairs that exclude each other: both are about how the last run ended, or about whether there was a success.
        // A held run is asked again by the next one, so nothing waits for an answer while it runs.
        HashSet<(LinkStatus, LinkStatus)> impossible =
        [
            (LinkStatus.Problem, LinkStatus.NeedsYou),
            (LinkStatus.Problem, LinkStatus.UpToDateExcept),
            (LinkStatus.NeedsYou, LinkStatus.UpToDateExcept),
            (LinkStatus.NeedsYou, LinkStatus.Working),
            (LinkStatus.NoBackupYet, LinkStatus.UpToDateExcept),
        ];
        var pairs = 0;
        foreach (var first in Causes.Keys)
        {
            foreach (var second in Causes.Keys.Where(s => s > first && !impossible.Contains((first, s))))
            {
                // The arrangement of the first last, except where it would undo the second.
                var link = Causes[first](Causes[second](Well));
                if (first == LinkStatus.NoBackupYet && second == LinkStatus.Late)
                {
                    link = link with { CreatedUtc = Now.AddDays(-8) };
                }

                Assert.True(first == LinkHealth.StatusOf(link, Now), $"{first} before {second}");
                pairs++;
            }
        }

        Assert.Equal(36 - impossible.Count, pairs);
        var both = Causes[LinkStatus.NeedsYou](Causes[LinkStatus.NoBackupYet](Well));
        Assert.Equal(LinkStatus.NeedsYou, LinkHealth.StatusOf(both, Now));
    }

    /// <summary>R-HLT-001.TC-1 (C2): what is no success leaves the time of the last one, and says so.</summary>
    [Theory]
    [InlineData(RunOutcome.Stopped, LinkStatus.Problem)]
    [InlineData(RunOutcome.Failed, LinkStatus.Problem)]
    [InlineData(RunOutcome.Held, LinkStatus.NeedsYou)]
    [InlineData(RunOutcome.CompleteWithSkips, LinkStatus.UpToDateExcept)]
    public void ARunThatIsNoSuccessIsNeverUpToDate(RunOutcome outcome, LinkStatus status)
    {
        Assert.Equal(status, LinkHealth.StatusOf(Well with { LastRun = Ended(outcome) }, Now));
        Assert.Equal(status, LinkHealth.StatusOf(Well with { LastSuccessUtc = null, CreatedUtc = Now, LastRun = Ended(outcome) }, Now));
    }

    [Fact]
    public void AnErrorThatCouldNotBeRecordedIsAProblem() =>
        Assert.Equal(LinkStatus.Problem, LinkHealth.StatusOf(Well with { HasBroken = true }, Now));

    /// <summary>R-HLT-001.TC-2 (C3): with a success and no further runs, the clock alone makes it late, then a problem.</summary>
    [Theory]
    [InlineData(0, LinkStatus.UpToDate)]
    [InlineData(7 * 24, LinkStatus.UpToDate)]
    [InlineData((7 * 24) + 1, LinkStatus.Late)]
    [InlineData(14 * 24, LinkStatus.Late)]
    [InlineData((14 * 24) + 1, LinkStatus.Problem)]
    [InlineData(4 * 365 * 24, LinkStatus.Problem)]
    public void ASuccessAges(int hours, LinkStatus status)
    {
        var link = Well with { LastSuccessUtc = Now };
        var later = Now.AddHours(hours);

        Assert.Equal(status, LinkHealth.StatusOf(link, later));
        Assert.Equal(status != LinkStatus.UpToDate, LinkHealth.IsLate(link, later));
        Assert.Equal(hours / 24, LinkHealth.DaysWithoutSuccess(link, later));
    }

    /// <summary>R-HLT-001.TC-2 (C3): a link that never ran is "No backup yet", and in trouble after twice the reminder time.</summary>
    [Theory]
    [InlineData(0, LinkStatus.NoBackupYet, false)]
    [InlineData(8, LinkStatus.NoBackupYet, true)]
    [InlineData(14, LinkStatus.NoBackupYet, true)]
    [InlineData(15, LinkStatus.Problem, true)]
    public void ALinkThatNeverRanAgesFromItsCreation(int days, LinkStatus status, bool isLate)
    {
        var link = new LinkFacts(Now, 7);

        Assert.Equal(status, LinkHealth.StatusOf(link, Now.AddDays(days)));
        Assert.Equal(isLate, LinkHealth.IsLate(link, Now.AddDays(days)));
    }

    /// <summary>R-HLT-001.TC-1 (C4): the overall status is the most serious of any link that is not paused.</summary>
    [Fact]
    public void TheOverallStatusIsTheMostSeriousOfAnyLinkNotPaused()
    {
        var late = Well with { LastSuccessUtc = Now.AddDays(-8) };
        var failed = Well with { LastRun = Ended(RunOutcome.Failed) };

        Assert.Equal(LinkStatus.UpToDate, LinkHealth.Overall([Well, Well], Now));
        Assert.Equal(LinkStatus.Late, LinkHealth.Overall([Well, late, Well with { IsRunning = true }], Now));
        Assert.Equal(LinkStatus.Late, LinkHealth.Overall([late, failed with { IsPaused = true }], Now));
        Assert.Equal(LinkStatus.Paused, LinkHealth.Overall([late with { IsPaused = true }], Now));
        Assert.Null(LinkHealth.Overall([], Now));
    }

    /// <summary>R-HLT-001.TC-3 (C6): asked every hour, a link late for 3 days is told of 3 times.</summary>
    [Fact]
    public void ALateLinkIsToldOfOnceADay()
    {
        var link = Well with { LastSuccessUtc = Now.AddDays(-7) };
        List<DateTime> told = [];
        for (var hour = 0; hour <= 3 * 24; hour++)
        {
            var now = Now.AddHours(hour);
            if (LinkHealth.ShouldRemind(link, now))
            {
                told.Add(now);
                link = link with { LastRemindedUtc = now };
            }
        }

        Assert.Equal([Now.AddHours(1), Now.AddHours(25), Now.AddHours(49)], told);
        Assert.False(LinkHealth.ShouldRemind(link with { LastRemindedUtc = null, IsPaused = true }, Now.AddDays(4)));
        Assert.True(LinkHealth.ShouldRemind(link with { LastRemindedUtc = Now.AddDays(400) }, Now.AddDays(4))); // the clock was wrong
    }

    private static StoredRun Ended(RunOutcome outcome) =>
        new(Guid.NewGuid(), Guid.Empty, Now.AddHours(-1), Now.AddHours(-1), outcome, 0, 0);
}
