using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>What a card shows of runs that nobody asked for (R-RUN-002, SCR-HOME-01.E4, S3), and stopping a run by hand.</summary>
public partial class TaskCardTests
{
    private static readonly RunResult Asks = new(RunOutcome.Held, 0, 0, [])
    {
        Held = new HeldChanges([new("a", false, 1, DateTime.UnixEpoch)], [], []),
    };

    /// <summary>Runs one destination by itself, as the scheduler does.</summary>
    private static Task<bool> RunDue(TaskCard card, BackupFacts backup, OneRun run, bool hasArrived = false, bool isRetry = false) =>
        card.RunDueAsync(backup.Id, hasArrived, isRetry, backup.Record(run));

    /// <summary>R-SAF-002: the run of one drive leaves the question of another as it is, and does not answer it.</summary>
    [Fact]
    public async Task ARunOfOneDriveLeavesTheQuestionOfAnother()
    {
        var time = new FakeTime(Now);
        BackupFacts[] drives = [Drive(time, "Home", 1), Drive(time, "Office", 1)];
        var agreed = 0;
        using var model = Several(time, drives, [(_, _) => Asks, (_, _) => Clean], (_, _) => agreed++);
        await model.UpdateAsync();
        var question = model.Backups[0].Message;
        (LinkStatus First, string? Message, LinkStatus Second)? during = null;

        Assert.True(await RunDue(model, drives[1], (progress, _) =>
        {
            progress.Report(new RunProgress(1, 4));
            during = (model.Backups[0].Status, model.Backups[0].Message, model.Backups[1].Status);
            return Clean;
        }));

        Assert.Equal((LinkStatus.NeedsYou, question, LinkStatus.Working), during);
        Assert.Equal((LinkStatus.NeedsYou, question, 0), (model.Backups[0].Status, model.Backups[0].Message, agreed));
        Assert.True(model.Backups[0].AnswerCommand.CanExecute(null));
    }

    /// <summary>What cannot start now is said, so that it is tried again: the card is busy, or the drive is not of this task.</summary>
    [Fact]
    public async Task ABusyCardStartsNothingByItself()
    {
        using var finish = new ManualResetEventSlim();
        var time = new FakeTime(Now);
        var backup = new BackupFacts(time);
        using var model = Model((_, cancel) =>
        {
            finish.Wait(cancel);
            return Clean;
        }, backup, time);

        var running = model.UpdateAsync();
        Assert.False(await RunDue(model, backup, (_, _) => throw new InvalidOperationException("two at once")));
        finish.Set();
        await running;

        Assert.False(await RunDue(model, new BackupFacts(time), (_, _) => throw new InvalidOperationException("another task")));
        model.StopAndWait(TimeSpan.Zero);
        Assert.False(await RunDue(model, backup, (_, _) => throw new InvalidOperationException("after the end")));
    }

    /// <summary>SCR-HOME-01.S3: after a trip the card says that it is catching up, and only then.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ADriveThatCameBackIsCatchingUp(bool hasArrived)
    {
        var time = new FakeTime(Now);
        var backup = Drive(time, "Home", 1);
        using var model = Several(time, [backup], [(_, _) => Clean]);
        List<string> during = [];

        await RunDue(model, backup, (progress, _) =>
        {
            during.Add(model.StatusText);
            progress.Report(new RunProgress(1, 4));
            during.Add(model.StatusText);
            return Clean;
        }, hasArrived);

        Assert.All(during, d => Assert.Equal(hasArrived, d.StartsWith("Catching up", StringComparison.Ordinal)));
        Assert.Contains("1 of 4", during[1], StringComparison.Ordinal);
        Assert.Equal(LinkStatus.UpToDate, model.Status);
    }

    /// <summary>R-RUN-002.C7, SCR-HOME-01.E4: files done of all, the file being copied, and the time left once it can be told.</summary>
    [Fact]
    public async Task ProgressTellsTheTimeLeftOnceItCanBeEstimated()
    {
        var time = new FakeTime(Now);
        var backup = Drive(time, "Home", 1);
        using var model = Several(time, [backup], [(_, _) => Clean]);

        await RunDue(model, backup, (progress, _) =>
        {
            progress.Report(new RunProgress(0, 4, 0, 1000, "Album.psd"));
            Assert.Equal(("Album.psd", 0), (model.CurrentFile, model.ProgressPercent));
            Assert.Equal("Copying, 0 of 4 files done", model.StatusText);

            // One large file: the bytes tell more than the files do.
            time.Advance(TimeSpan.FromSeconds(5));
            progress.Report(new RunProgress(0, 4, 250, 1000, "Album.psd"));
            Assert.Equal((25, "Copying, 0 of 4 files done"), (model.ProgressPercent, model.StatusText));

            time.Advance(TimeSpan.FromSeconds(95));
            progress.Report(new RunProgress(1, 4, 250, 1000, "Second.psd"));
            Assert.Equal("Copying, 1 of 4 files done · about 5 minutes left", model.StatusText);

            time.Advance(TimeSpan.FromSeconds(100));
            progress.Report(new RunProgress(3, 4, 900, 1000, "Last.psd"));
            Assert.Equal("Copying, 3 of 4 files done · less than a minute left", model.StatusText);
            return Clean;
        });

        Assert.Null(model.CurrentFile);
    }

    /// <summary>R-RUN-002.C7: what is told every second is shown every second, and no more often than that without a new percent.</summary>
    [Fact]
    public async Task ProgressIsShownEverySecond()
    {
        var time = new FakeTime(Now);
        var backup = Drive(time, "Home", 1);
        using var model = Several(time, [backup], [(_, _) => Clean]);

        await RunDue(model, backup, (progress, _) =>
        {
            progress.Report(new RunProgress(0, 1000, 0, 0, "1"));
            progress.Report(new RunProgress(1, 1000, 0, 0, "2"));
            Assert.Equal("1", model.CurrentFile);
            time.Advance(TimeSpan.FromSeconds(1));
            progress.Report(new RunProgress(2, 1000, 0, 0, "3"));
            Assert.Equal("3", model.CurrentFile);
            return Clean;
        });
    }

    /// <summary>F-RUN-2.C2, SCR-TASK-01.E3: a run is stopped by hand; the next one can be started.</summary>
    [Fact]
    public async Task ARunIsStoppedByHand()
    {
        var time = new FakeTime(Now);
        var backup = Drive(time, "Home", 1);
        using var started = new ManualResetEventSlim();
        using var model = Several(time, [backup], [(_, _) => Clean]);
        Assert.False(model.StopCommand.CanExecute(null));

        var running = RunDue(model, backup, (_, cancel) =>
        {
            started.Set();
            cancel.WaitHandle.WaitOne();
            return new(RunOutcome.Stopped, 0, 0, []);
        });
        started.Wait();
        Assert.True(model.StopCommand.CanExecute(null));
        model.StopCommand.Execute(null);

        Assert.True(await running);
        Assert.Equal(LinkStatus.Problem, model.Status);
        await model.UpdateAsync();
        Assert.Equal(LinkStatus.UpToDate, model.Status);
    }

    /// <summary>R-CPY-001.C4: the tries for one drive are not used up or begun again by the runs of another.</summary>
    [Fact]
    public async Task EachDriveIsTriedAgainForItself()
    {
        var time = new FakeTime(Now);
        RunResult open = new(RunOutcome.CompleteWithSkips, 0, 0, [new("Budget.xlsx", SkipReason.InUse)]);
        BackupFacts[] drives = [Drive(time, "Home", 1), Drive(time, "Office", 1)];
        List<(Guid, TimeSpan)> again = [];
        using var model = Several(time, drives, [(_, _) => open, (_, _) => Clean], tryAgain: id => again.Add((id, time.GetUtcNow() - Now)));
        await model.UpdateAsync();

        time.Advance(TimeSpan.FromMinutes(1));
        await RunDue(model, drives[0], (_, _) => open, isRetry: true);
        await RunDue(model, drives[1], (_, _) => Clean);
        time.Advance(TimeSpan.FromMinutes(4));
        await RunDue(model, drives[0], (_, _) => open, isRetry: true);
        time.Advance(TimeSpan.FromMinutes(10));
        await RunDue(model, drives[0], (_, _) => open, isRetry: true);
        time.Advance(TimeSpan.FromHours(3));

        Assert.Equal([1, 5, 15], again.Select(a => a.Item2.TotalMinutes));
        Assert.All(again, a => Assert.Equal(drives[0].Id, a.Item1));
    }

    /// <summary>UXR-GEN-004.C2: a problem that every run by itself meets again is told once a day, not with every run.</summary>
    [Fact]
    public async Task ARepeatedProblemIsToldOnceADay()
    {
        var time = new FakeTime(Now);
        var backup = Drive(time, "Home", 1);
        using var model = Several(time, [backup], [(_, _) => Clean]);
        List<Notification> told = [];
        model.Notifier.Due += (_, e) => told.Add(e);

        for (var i = 0; i < 20; i++)
        {
            await RunDue(model, backup, (_, _) => i % 2 == 0 ? new(RunOutcome.Failed, 0, 0, []) : Asks);
            time.Advance(TimeSpan.FromMinutes(15));
        }

        Assert.Equal([NotificationKind.LateOrProblem, NotificationKind.Question], told.Select(t => t.Kind));
    }

    /// <summary>R-RUN-001.C6: a file that waits for mains power says so, and that nothing has to be done.</summary>
    [Fact]
    public async Task ALargeFileThatWaitsForPowerSaysSo()
    {
        var time = new FakeTime(Now);
        var backup = Drive(time, "Home", 1);
        using var model = Several(time, [backup], [(_, _) => Clean]);

        await RunDue(model, backup, (_, _) => new(RunOutcome.CompleteWithSkips, 1, 0, [new("Film.mov", SkipReason.SavesPower)]));

        Assert.Contains("“Film.mov”", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("battery", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("by itself", model.Backups[0].Message, StringComparison.Ordinal);
    }
}
