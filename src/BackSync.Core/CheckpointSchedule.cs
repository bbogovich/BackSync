namespace BackSync.Core;

/// <summary>Works out when the next checkpoint of a repeating task is due (R-CHK-002).</summary>
public static class CheckpointSchedule
{
    private static readonly TimeSpan AfterAFailedOne = TimeSpan.FromDays(1);
    private static readonly TimeSpan AfterOneCutOff = TimeSpan.FromHours(1);
    private static readonly TimeSpan ClockMayBeOff = TimeSpan.FromDays(1);
    private const int DaysToConnect = 7;

    /// <summary>
    /// One period after the date that the last finished checkpoint bears, at the same time of the day where the user
    /// lives; in a shorter month on its last day (C2). It is a single time, however many periods have passed (C3).
    /// </summary>
    /// <param name="finished">The last run that finished a checkpoint, also one that lacks files.</param>
    /// <param name="last">The last run, whatever became of it: a full copy that fails is not repeated at once (C5).</param>
    /// <returns>A time in the past when it is due now.</returns>
    public static DateTime DueUtc(
        RepeatEvery repeat, StoredRun? finished, StoredRun? last, DateTime nowUtc, TimeZoneInfo zone)
    {
        // The clock was ahead then. Counting from that time would save none until it has come.
        bool IsPast(DateTime time) => time <= nowUtc + ClockMayBeOff;

        var due = finished is not null && IsPast(finished.StartedUtc) ? Next(repeat, finished.StartedUtc, zone) : DateTime.MinValue;
        var pause = last?.Outcome switch
        {
            RunOutcome.Failed => AfterAFailedOne,
            RunOutcome.Stopped => AfterOneCutOff,
            _ => TimeSpan.Zero,
        };
        if (last is not null && pause > TimeSpan.Zero && (last.EndedUtc ?? last.StartedUtc) is var ended && IsPast(ended)
            && ended + pause > due)
        {
            due = ended + pause;
        }

        return due;
    }

    /// <summary>The user is reminded a week after one was due and not saved: until then its drive can be connected.</summary>
    public static int RemindDays(RepeatEvery repeat) => DaysToConnect + repeat switch
    {
        RepeatEvery.Week => 7,
        RepeatEvery.Month => 31,
        _ => 92,
    };

    private static DateTime Next(RepeatEvery repeat, DateTime lastUtc, TimeZoneInfo zone)
    {
        var last = TimeZoneInfo.ConvertTimeFromUtc(lastUtc, zone);
        var next = repeat switch
        {
            RepeatEvery.Week => last.AddDays(7),
            RepeatEvery.Month => last.AddMonths(1),
            _ => last.AddMonths(3),
        };
        while (zone.IsInvalidTime(next))
        {
            next = next.AddHours(1); // the clock is set forward over it
        }

        return TimeZoneInfo.ConvertTimeToUtc(next, zone);
    }
}
