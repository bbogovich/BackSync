using BackSync.Core;

namespace BackSync.Presentation.Tests;

public class HomeViewModelTests
{
    private static readonly RunResult Clean = new(RunOutcome.Complete, 2, 0, []);

    private static HomeViewModel Model(BackupRun run) => new(run, "/original", "/backup", new FixedTime());

    [Fact]
    public void ItStartsUncheckedAndCanUpdate()
    {
        using var model = Model((_, _) => Clean);

        Assert.Equal(StatusKind.NotChecked, model.Status);
        Assert.True(model.UpdateCommand.CanExecute(null));
        Assert.Null(model.Message);
    }

    [Fact]
    public async Task ACompleteRunIsUpToDateWithTheTime()
    {
        using var model = Model((_, _) => Clean);

        await model.UpdateAsync();

        Assert.Equal(StatusKind.UpToDate, model.Status);
        Assert.StartsWith(Texts.StatusUpToDate, model.StatusText, StringComparison.Ordinal);
        Assert.Contains("14", model.StatusText, StringComparison.Ordinal);
        Assert.Equal(Texts.HomeTitleAllWell, model.Title);
    }

    [Fact]
    public async Task SkippedFilesAreCountedAndExplained()
    {
        using var model = Model((_, _) => new(RunOutcome.CompleteWithSkips, 1, 0,
            [new("Budget.xlsx", SkipReason.CopyFailed), new("b", SkipReason.Link)]));

        await model.UpdateAsync();

        Assert.Equal(StatusKind.UpToDateExcept, model.Status);
        Assert.Contains("2", model.StatusText, StringComparison.Ordinal);
        Assert.Contains("Budget.xlsx", model.Message, StringComparison.Ordinal);
        Assert.Contains("online only", model.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AMissingOriginalNamesTheFolder()
    {
        using var model = Model((_, _) => new(RunOutcome.Failed, 0, 0, []));

        await model.UpdateAsync();

        Assert.Equal(StatusKind.Problem, model.Status);
        Assert.Contains("/original", model.Message, StringComparison.Ordinal);
    }

    /// <summary>R-PLC-001.V1: a place that is away is named, with what to do; it is no problem of the backup.</summary>
    [Fact]
    public async Task AFolderThatIsAwayIsNamed()
    {
        var run = new RunResult(RunOutcome.NotStarted, 0, 0, []);
        using var one = Model((_, _) => run with { Away = ["/backup"] });
        using var both = Model((_, _) => run with { Away = ["/original", "/backup"] });

        await one.UpdateAsync();
        await both.UpdateAsync();

        Assert.Equal((StatusKind.Away, Texts.StatusAway), (one.Status, one.StatusText));
        Assert.Contains("/backup", one.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("/original", one.Message, StringComparison.Ordinal);
        Assert.Contains("/original", both.Message, StringComparison.Ordinal);
        Assert.Contains("/backup", both.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnUnexpectedErrorIsAProblemWithoutItsRawText()
    {
        using var model = Model((_, _) => throw new InvalidOperationException("0x80070005"));

        await model.UpdateAsync();

        Assert.Equal(StatusKind.Problem, model.Status);
        Assert.DoesNotContain("0x80070005", model.Message, StringComparison.Ordinal);
        Assert.True(model.UpdateCommand.CanExecute(null));
    }

    [Fact]
    public async Task WhileRunningItShowsProgressAndRefusesASecondRun()
    {
        using var reported = new ManualResetEventSlim();
        using var finish = new ManualResetEventSlim();
        var runs = 0;
        using var model = Model((progress, cancel) =>
        {
            runs++;
            progress.Report(new RunProgress(1, 4));
            reported.Set();
            finish.Wait(cancel);
            return Clean;
        });

        var running = model.UpdateAsync();
        reported.Wait();
        var second = model.UpdateAsync();

        Assert.True(second.IsCompleted);
        Assert.Equal(StatusKind.Working, model.Status);
        Assert.True(SpinWait.SpinUntil(() => model.ProgressPercent == 25, TimeSpan.FromSeconds(10)));
        Assert.False(model.UpdateCommand.CanExecute(null));
        finish.Set();
        await running;
        Assert.Equal(1, runs);
        Assert.False(model.IsRunning);
    }

    /// <summary>R-RUN-001.C3: ending the app stops the run and waits until its copy is discarded.</summary>
    [Fact]
    public async Task StoppingWaitsForTheRunAndAllowsNoOther()
    {
        using var started = new ManualResetEventSlim();
        var discarded = false;
        using var model = Model((_, cancel) =>
        {
            started.Set();
            cancel.WaitHandle.WaitOne();
            discarded = true;
            return new(RunOutcome.Stopped, 0, 0, []);
        });
        var running = model.UpdateAsync();
        started.Wait();

        Assert.True(model.StopAndWait(TimeSpan.FromSeconds(10)));

        Assert.True(discarded);
        await running;
        Assert.False(model.UpdateCommand.CanExecute(null));
    }

    [Fact]
    public void StoppingWithNothingRunningReturnsAtOnce()
    {
        using var model = Model((_, _) => Clean);

        Assert.True(model.StopAndWait(TimeSpan.Zero));
    }

    [Fact]
    public void TheLastSuccessIsShownFromTheStartButIsNotCalledUpToDate()
    {
        using var model = new HomeViewModel(
            (_, _) => Clean, "/original", "/backup", new FixedTime(),
            lastSuccessUtc: new DateTime(2025, 3, 7, 9, 5, 0, DateTimeKind.Utc));

        Assert.Equal(StatusKind.NotChecked, model.Status);
        Assert.StartsWith(Texts.StatusNotChecked, model.StatusText, StringComparison.Ordinal);
        Assert.Contains("2025", model.StatusText, StringComparison.Ordinal);
    }

    /// <summary>R-DAT-001.C3: the user is told that the data was damaged and the folders must be compared again.</summary>
    [Fact]
    public async Task DamagedDataIsExplainedForAsLongAsBackSyncRuns()
    {
        var notice = HomeViewModel.NoticeFor(new(StoreState.StartedAgain, "/data/a.db", DamagedCopy: "/data/copy.db"));
        using var model = new HomeViewModel((_, _) => Clean, "/original", "/backup", new FixedTime(), notice);

        Assert.Contains("/data/copy.db", model.Notice, StringComparison.Ordinal);
        Assert.True(model.UpdateCommand.CanExecute(null));
        await model.UpdateAsync();
        Assert.Equal(StatusKind.UpToDate, model.Status);
        Assert.Equal(notice, model.Notice);
        Assert.Equal(Texts.HomeTitle, model.Title);
    }

    /// <summary>R-DAT-001.C8: data of a newer version is refused with a message, and nothing is copied.</summary>
    [Theory]
    [InlineData(StoreState.TooNew)]
    [InlineData(StoreState.Unavailable)]
    public async Task WithoutItsDataBackSyncCopiesNothingAndSaysWhy(StoreState state)
    {
        var notice = HomeViewModel.NoticeFor(new(state, "/data/a.db", Error: new IOException("0x80070005")));
        using var model = new HomeViewModel(null, "/original", "/backup", new FixedTime(), notice);

        Assert.Equal(StatusKind.Problem, model.Status);
        Assert.Contains("/data/a.db", model.Notice, StringComparison.Ordinal);
        Assert.DoesNotContain("0x80070005", model.Notice, StringComparison.Ordinal);
        Assert.False(model.UpdateCommand.CanExecute(null));
        await model.UpdateAsync();
        Assert.Equal(StatusKind.Problem, model.Status);
    }

    [Fact]
    public void ReadyDataNeedsNoNotice() =>
        Assert.Null(HomeViewModel.NoticeFor(new(StoreState.Ready, "/data/a.db")));

    private sealed class FixedTime : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(2026, 12, 26, 14, 14, 0, TimeSpan.Zero);
    }
}
