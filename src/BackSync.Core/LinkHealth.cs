namespace BackSync.Core;

/// <summary>The words for a status (ST-1), the most serious first: when several apply, the first one is shown (ST-1.V1).</summary>
public enum LinkStatus
{
    /// <summary>The last run did not finish, or the last success is older than twice the reminder time.</summary>
    Problem,

    /// <summary>A question is waiting.</summary>
    NeedsYou,

    /// <summary>No run has ever finished.</summary>
    NoBackupYet,

    /// <summary>The last success is older than the reminder time.</summary>
    Late,

    /// <summary>The last run finished, but left files as they are.</summary>
    UpToDateExcept,
    Working,
    Paused,

    /// <summary>One of the two folders cannot be reached.</summary>
    Away,
    UpToDate,
}

/// <summary>What the status of a link is worked out from, together with the clock (A-HLT-1.K1).</summary>
/// <param name="CreatedUtc">When the link was made; it counts while there is no success.</param>
/// <param name="RemindDays">After how many days without a success the link is late; null when it never is.</param>
public sealed record LinkFacts(DateTime CreatedUtc, int? RemindDays)
{
    public DateTime? LastSuccessUtc { get; init; }

    /// <summary>The last run, but never the one that is going on.</summary>
    public StoredRun? LastRun { get; init; }

    /// <summary>When the user was last told that the link is late.</summary>
    public DateTime? LastRemindedUtc { get; init; }

    /// <summary>The folders that cannot be used now, each with the reason.</summary>
    public IReadOnlyList<AwayFolder> Away { get; init; } = [];

    /// <summary>Questions about single files that have no answer yet (R-SAF-001).</summary>
    public int OpenQuestions { get; init; }

    public bool IsPaused { get; init; }

    public bool IsRunning { get; init; }

    /// <summary>Whether the last run ended with an error that may not have been recorded.</summary>
    public bool HasBroken { get; init; }
}

/// <summary>Works out the status of links from what is stored and the clock (A-HLT-1, R-HLT-001).</summary>
public static class LinkHealth
{
    /// <summary>The first status of <see cref="LinkStatus"/> that applies, also while a run is going on: a run that hangs must not hide that the backup is late.</summary>
    public static LinkStatus StatusOf(LinkFacts link, DateTime nowUtc)
    {
        var outcome = link.LastRun?.Outcome;
        if (link.HasBroken || outcome is RunOutcome.Failed or RunOutcome.Stopped || Age(link, nowUtc) > 2 * Reminder(link))
        {
            return LinkStatus.Problem;
        }

        // The next run asks again, so nothing waits for an answer while it is going on.
        if (!link.IsRunning && (outcome == RunOutcome.Held || link.OpenQuestions > 0 || link.Away.Any(a => a.State == PlaceState.Unsure)))
        {
            return LinkStatus.NeedsYou;
        }

        // A run that left files as they are has finished, though it is no success.
        if (link.LastSuccessUtc is null && outcome != RunOutcome.CompleteWithSkips)
        {
            return LinkStatus.NoBackupYet;
        }

        return IsLate(link, nowUtc) ? LinkStatus.Late
            : outcome == RunOutcome.CompleteWithSkips ? LinkStatus.UpToDateExcept
            : link.IsRunning ? LinkStatus.Working
            : link.IsPaused ? LinkStatus.Paused
            : link.Away.Count > 0 ? LinkStatus.Away
            : LinkStatus.UpToDate;
    }

    /// <summary>The most serious status of the links that are not paused; paused when all are, nothing when there is no link.</summary>
    public static LinkStatus? Overall(IEnumerable<LinkFacts> links, DateTime nowUtc)
    {
        var all = links.ToList();
        return all.Count == 0 ? null
            : all.Where(l => !l.IsPaused).Select(l => (LinkStatus?)StatusOf(l, nowUtc)).Min() ?? LinkStatus.Paused;
    }

    public static bool IsLate(LinkFacts link, DateTime nowUtc) => Age(link, nowUtc) > Reminder(link);

    /// <summary>Whole days since the last success, or since the link was made when there was none.</summary>
    public static int DaysWithoutSuccess(LinkFacts link, DateTime nowUtc) => Math.Max(0, Age(link, nowUtc).Days);

    /// <summary>Whether to tell the user now that the link is late: at most once a day (UXR-GEN-004.C2).</summary>
    public static bool ShouldRemind(LinkFacts link, DateTime nowUtc) =>
        IsLate(link, nowUtc) && !link.IsPaused
        && (link.LastRemindedUtc is not { } last || last > nowUtc || nowUtc - last >= TimeSpan.FromDays(1));

    private static TimeSpan Age(LinkFacts link, DateTime nowUtc) => nowUtc - (link.LastSuccessUtc ?? link.CreatedUtc);

    private static TimeSpan? Reminder(LinkFacts link) => link.RemindDays is { } days ? TimeSpan.FromDays(days) : null;
}
