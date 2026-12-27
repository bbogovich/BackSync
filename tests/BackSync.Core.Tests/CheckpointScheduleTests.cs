namespace BackSync.Core.Tests;

/// <summary>When the next checkpoint is due (R-CHK-002.C2, C5).</summary>
public sealed class CheckpointScheduleTests
{
    private static readonly TimeZoneInfo Berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

    /// <summary>R-CHK-002.TC-1: the same day of a later month, or its last day when it is shorter.</summary>
    [Theory]
    [InlineData(RepeatEvery.Week, "2026-12-28 09:00", "2027-01-04 09:00")]
    [InlineData(RepeatEvery.Month, "2027-01-31 09:00", "2027-02-28 09:00")]
    [InlineData(RepeatEvery.Month, "2028-01-31 09:00", "2028-02-29 09:00")]
    [InlineData(RepeatEvery.Month, "2027-02-28 09:00", "2027-03-28 09:00")]
    [InlineData(RepeatEvery.Month, "2026-12-15 09:00", "2027-01-15 09:00")]
    [InlineData(RepeatEvery.Quarter, "2026-11-30 09:00", "2027-02-28 09:00")]
    public void TheNextIsDueOnePeriodAfterTheLastFinishedOne(RepeatEvery repeat, string last, string due) =>
        Assert.Equal(Utc(due), Due(repeat, Finished(Utc(last)), TimeZoneInfo.Utc));

    /// <summary>The clock of the wall counts, not the number of hours.</summary>
    [Theory]
    [InlineData(RepeatEvery.Week, "2027-03-22 08:00", "2027-03-29 07:00")] // 9:00 in winter, 9:00 in summer
    [InlineData(RepeatEvery.Month, "2027-10-15 07:00", "2027-11-15 08:00")]
    [InlineData(RepeatEvery.Month, "2027-02-28 01:30", "2027-03-28 01:30")] // 2:30 does not exist that day: 3:30
    [InlineData(RepeatEvery.Month, "2027-01-30 23:30", "2027-02-27 23:30")] // half past midnight of the 31st and the 28th
    public void DaylightSavingDoesNotMoveTheTimeOfTheDay(RepeatEvery repeat, string last, string due) =>
        Assert.Equal(Utc(due), Due(repeat, Finished(Utc(last)), Berlin));

    [Fact]
    public void WithoutAFinishedOneItIsDueAtOnce() =>
        Assert.True(Due(RepeatEvery.Month, null, TimeZoneInfo.Utc) <= Utc("2027-01-01 09:00"));

    /// <summary>R-CHK-002.C5: a full copy that fails is not repeated without end.</summary>
    [Fact]
    public void AfterAFailedRunItWaitsADayAndAfterOneThatWasCutOffAnHour()
    {
        var ended = Utc("2027-02-10 10:00");
        var before = Finished(Utc("2027-01-01 09:00"));

        Assert.Equal(ended.AddDays(1), Due(RepeatEvery.Month, before, TimeZoneInfo.Utc, Run(ended.AddMinutes(-5), ended, RunOutcome.Failed)));
        Assert.Equal(ended.AddHours(1), Due(RepeatEvery.Month, before, TimeZoneInfo.Utc, Run(ended.AddMinutes(-5), ended, RunOutcome.Stopped)));

        // BackSync itself was cut off: only the start is known.
        Assert.Equal(ended.AddHours(1), Due(RepeatEvery.Month, before, TimeZoneInfo.Utc, Run(ended, null, RunOutcome.Stopped)));

        // One that the user asked for in between and that failed brings nothing forward.
        Assert.Equal(
            Utc("2027-03-01 09:00"),
            Due(RepeatEvery.Month, Finished(Utc("2027-02-01 09:00")), TimeZoneInfo.Utc, Run(ended, ended, RunOutcome.Failed)));
    }

    /// <summary>The clock was years ahead when the last was saved: that must not hold up all others until then.</summary>
    [Fact]
    public void ATimeThatIsStillToComeDoesNotCount()
    {
        var (now, ahead) = (Utc("2027-01-01 09:00"), Utc("2035-01-01 09:00"));
        Assert.True(CheckpointSchedule.DueUtc(RepeatEvery.Month, Finished(ahead), Finished(ahead), now, TimeZoneInfo.Utc) <= now);
        Assert.True(CheckpointSchedule.DueUtc(RepeatEvery.Month, null, Run(ahead, ahead, RunOutcome.Failed), now, TimeZoneInfo.Utc) <= now);

        // A clock that was only set right by some minutes does not save another at once.
        Assert.True(CheckpointSchedule.DueUtc(
            RepeatEvery.Month, Finished(now.AddMinutes(10)), Finished(now.AddMinutes(10)), now, TimeZoneInfo.Utc) > now.AddDays(27));
    }

    private static DateTime Due(RepeatEvery repeat, StoredRun? finished, TimeZoneInfo zone, StoredRun? last = null) =>
        CheckpointSchedule.DueUtc(repeat, finished, last ?? finished, Utc("2029-01-01 00:00"), zone);

    private static StoredRun Finished(DateTime started) => Run(started, started.AddHours(3), RunOutcome.CompleteWithSkips);

    private static StoredRun Run(DateTime started, DateTime? ended, RunOutcome outcome) =>
        new(Guid.NewGuid(), Guid.NewGuid(), started, ended, outcome, 0, 0);

    private static DateTime Utc(string text) =>
        DateTime.SpecifyKind(DateTime.Parse(text, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
}
