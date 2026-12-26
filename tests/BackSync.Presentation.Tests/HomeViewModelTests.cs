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
    }

    [Fact]
    public async Task AMissingOriginalNamesTheFolder()
    {
        using var model = Model((_, _) => new(RunOutcome.Failed, 0, 0, []));

        await model.UpdateAsync();

        Assert.Equal(StatusKind.Problem, model.Status);
        Assert.Contains("/original", model.Message, StringComparison.Ordinal);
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

    private sealed class FixedTime : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(2026, 12, 26, 14, 14, 0, TimeSpan.Zero);
    }
}
