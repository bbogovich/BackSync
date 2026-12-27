using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>R-SAF-002.C5 to C8 on Home and beside the clock (SCR-HOME-01.S4, SCR-HOME-02.E3, UC-SAFE-02).</summary>
public partial class TaskCardTests
{
    private static RunResult HeldFor(LargeChange change) => new(RunOutcome.Held, 0, 0, []) { Large = [change] };

    /// <summary>TC-3 (C5): the numbers and the side are on Home, and the line and the attention bar open the question.</summary>
    [Fact]
    public async Task ALargeChangeIsShownAndOpensItsQuestion()
    {
        var change = Large.Change(gone: 340, known: 500);
        using var model = Model((_, _) => HeldFor(change));
        List<LargeChangeViewModel> opened = [];
        model.QuestionOpened += (_, e) => opened.Add(e);

        await model.UpdateAsync();

        var line = Assert.Single(model.Backups);
        Assert.Equal(LinkStatus.NeedsYou, model.Status);
        Assert.Contains("340 of 500 files are gone from “/original”", line.Message, StringComparison.Ordinal);
        Assert.Contains("“/backup”", line.Message, StringComparison.Ordinal);
        Assert.Contains("340 of 500 files are gone", HomeOf(model).Notice, StringComparison.Ordinal);
        Assert.NotNull(line.AnswerText);
        Assert.Equal(line.AnswerText, HomeOf(model).QuestionText);

        await line.AnswerAsync();
        HomeOf(model).OpenQuestionCommand.Execute(null);
        Assert.Equal(2, opened.Count);
        Assert.All(opened, o => Assert.Same(change, o.Change));
        Assert.Equal(LinkStatus.NeedsYou, model.Status); // opening it is no answer
    }

    /// <summary>C6: only the answer that names the files goes ahead, and the backup runs.</summary>
    [Fact]
    public async Task GoingAheadAgreesToWhatWasShownAndRuns()
    {
        LargeChange? agreed = null;
        var change = Large.Change(gone: 340, known: 500);
        using var model = Model((_, _) => agreed is null ? HeldFor(change) : Clean, agreeLarge: c => agreed = c);
        LargeChangeViewModel? question = null;
        model.QuestionOpened += (_, e) => question = e;
        await model.UpdateAsync();
        Assert.True(model.OpenQuestion(model.Backups[0].Id));

        await question!.ProceedAsync();

        Assert.Same(change, agreed);
        Assert.Equal(LinkStatus.UpToDate, model.Status);
        Assert.Null(HomeOf(model).Notice);
        Assert.Null(HomeOf(model).QuestionText);
        Assert.False(model.OpenQuestion(model.Backups[0].Id));
    }

    /// <summary>C7, DLG-SAFE-02.I2: after "Put them back" the task goes on.</summary>
    [Fact]
    public async Task PuttingBackRunsTheBackupAfterwards()
    {
        LargeChange? back = null;
        var change = Large.Change(gone: 340, known: 500);
        using var model = Model(
            (_, _) => back is null ? HeldFor(change) : Clean, putBack: c =>
            {
                back = c;
                return Clean;
            });
        LargeChangeViewModel? question = null;
        model.QuestionOpened += (_, e) => question = e;
        await model.UpdateAsync();
        HomeOf(model).OpenQuestionCommand.Execute(null);

        await question!.PutBackAsync();

        Assert.Same(change, back);
        Assert.Equal(LinkStatus.UpToDate, model.Status);
    }

    /// <summary>What could not be put back goes on waiting, and is told with a file and what to do.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WhatCouldNotBePutBackIsTold(bool breaks)
    {
        var left = Large.Change(gone: 340, known: 500);
        using var model = Model((_, _) => HeldFor(left), putBack: _ =>
        {
            left = Large.Change(gone: 2, known: 500);
            return breaks ? throw new IOException() : Clean with { Outcome = RunOutcome.CompleteWithSkips };
        });
        LargeChangeViewModel? question = null;
        model.QuestionOpened += (_, e) => question = e;
        await model.UpdateAsync();
        HomeOf(model).OpenQuestionCommand.Execute(null);

        await question!.PutBackAsync();

        Assert.Equal(LinkStatus.NeedsYou, model.Status);
        Assert.Contains("could not put back 2 files, for example “2024/1.jpg”", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.NotNull(model.Backups[0].AnswerText);

        await model.UpdateAsync();
        Assert.DoesNotContain("could not put back", model.Backups[0].Message, StringComparison.Ordinal);
    }

    /// <summary>An answer given while the backup runs is not lost.</summary>
    [Fact]
    public async Task AnAnswerDuringARunWaitsForItsEnd()
    {
        LargeChange? agreed = null;
        using var go = new ManualResetEventSlim(true);
        var change = Large.Change(gone: 340, known: 500);
        using var model = Model(
            (_, cancel) =>
            {
                go.Wait(TimeSpan.FromSeconds(10), cancel);
                return agreed is null ? HeldFor(change) : Clean;
            },
            agreeLarge: c => agreed = c);
        LargeChangeViewModel? question = null;
        model.QuestionOpened += (_, e) => question = e;
        await model.UpdateAsync();
        HomeOf(model).OpenQuestionCommand.Execute(null);

        go.Reset();
        var running = model.UpdateAsync();
        Assert.False(model.OpenQuestion(model.Backups[0].Id)); // while it runs nobody knows whether it is still there
        var answered = question!.ProceedAsync();
        Assert.Null(agreed);
        go.Set();
        await running;
        await answered;

        Assert.Same(change, agreed);
        Assert.Equal(LinkStatus.UpToDate, model.Status);
    }

    /// <summary>After a restart the question is still open, without the numbers until BackSync has looked.</summary>
    [Fact]
    public void AfterARestartItSaysThatAQuestionWaits()
    {
        var time = new FakeTime(Now);
        var backup = new BackupFacts(time) { IsLargeBefore = true };
        backup.Facts = backup.Facts with { LastRun = backup.Ended(RunOutcome.Held) };
        using var model = Model((_, _) => Clean, backup, time);

        Assert.Equal(LinkStatus.NeedsYou, model.Status);
        Assert.Contains("Many files", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.DoesNotContain("already holds files", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Null(model.Backups[0].AnswerText);
        Assert.Null(HomeOf(model).QuestionText);
    }

    /// <summary>C8: when the look finds the change gone, the question goes without a run.</summary>
    [Fact]
    public async Task AWithdrawnQuestionIsNoLongerShown()
    {
        var time = new FakeTime(Now);
        var backup = new BackupFacts(time);
        using var model = Model((_, _) => HeldFor(Large.Change(gone: 340, known: 500)), backup, time);
        await model.UpdateAsync();
        backup.Looking = () => (backup.Large, backup.Facts) = (null, backup.Facts with { LastRun = null, LastSuccessUtc = Now.UtcDateTime });

        model.Start();
        time.Advance(TimeSpan.FromHours(1));

        Assert.Null(HomeOf(model).Notice);
        Assert.Null(HomeOf(model).QuestionText);
        Assert.Null(model.Backups[0].Message);
        Assert.Equal(LinkStatus.UpToDate, model.Status);
    }

    /// <summary>R-BAK-002.C7: each drive has its own question, and an answer goes to the drive it was given for.</summary>
    [Fact]
    public async Task EachDriveHasItsOwnQuestion()
    {
        var time = new FakeTime(Now);
        BackupFacts[] backups = [Drive(time, "/one", 0), Drive(time, "/two", 0)];
        List<Guid> agreed = [];
        var change = Large.Change(gone: 340, known: 500);
        using var model = Several(
            time, backups, [.. backups.Select(b => (OneRun)((_, _) => agreed.Contains(b.Id) ? Clean : HeldFor(change)))],
            large: new((id, _) => agreed.Add(id), (_, _, _) => Clean));
        LargeChangeViewModel? question = null;
        model.QuestionOpened += (_, e) => question = e;
        await model.UpdateAsync();

        await model.Backups[1].AnswerAsync();
        await question!.ProceedAsync();

        Assert.Equal([backups[1].Id], agreed);
        Assert.Equal([LinkStatus.NeedsYou, LinkStatus.UpToDate], model.Backups.Select(b => b.Status));
        Assert.Contains("“/one”", HomeOf(model).Notice, StringComparison.Ordinal);
    }

    /// <summary>UC-SAFE-02.T1, UXR-GEN-004.C2: told once a day; an answer ends that, so another change is told at once.</summary>
    [Theory]
    [InlineData(340, 0, "340 files would be removed from the backup")]
    [InlineData(0, 340, "340 files would be replaced in the backup")]
    [InlineData(300, 40, "340 files would be removed from the backup or replaced in it")]
    public async Task ALargeChangeIsToldBesideTheClock(int gone, int changed, string text)
    {
        var agreed = false;
        var time = new FakeTime(Now);
        using var model = Model(
            (_, _) => agreed ? Clean : HeldFor(Large.Change(gone, 500, changed)), time: time, agreeLarge: _ => agreed = true);
        LargeChangeViewModel? question = null;
        model.QuestionOpened += (_, e) => question = e;
        var told = Told(model);
        await model.UpdateAsync();
        await model.UpdateAsync();

        var one = Assert.Single(told);
        Assert.Equal((NotificationKind.Question, model.Backups[0].Id), (one.Kind, one.About));
        Assert.Contains("“/original”", one.Text, StringComparison.Ordinal);
        Assert.Contains(text, one.Text, StringComparison.Ordinal);

        HomeOf(model).OpenQuestionCommand.Execute(null);
        await question!.ProceedAsync();
        agreed = false;
        await model.UpdateAsync();
        time.Advance(TimeSpan.FromMinutes(5)); // two are shown apart
        Assert.Equal(2, told.Count);
    }
}
