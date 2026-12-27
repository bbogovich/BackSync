using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>R-UI-002.TC-2 (C3, C4): what a run tells beside the clock, and what it does not.</summary>
public partial class TaskCardTests
{
    internal static List<Notification> Told(TaskCard model) => Told(model.Notifier);

    internal static List<Notification> Told(Notifier notifier)
    {
        List<Notification> told = [];
        notifier.Due += (_, e) => told.Add(e);
        return told;
    }

    [Fact]
    public async Task TwelveQuestionsAreOneNotificationAndItsClickOpensTheFirst()
    {
        SyncQuestion[] questions = [.. Enumerable.Range(1, 12).Select(i => new SyncQuestion(QuestionKind.TwoVersions, $"{i}.xlsx", null, null))];
        var time = new FakeTime(Now);
        using var model = Model((_, _) => Clean with { Questions = questions }, time: time);
        var told = Told(model);
        Notification? opened = null;
        model.Notifier.Opened += (_, e) => opened = e;

        await model.UpdateAsync();
        model.Notifier.Click();

        var one = Assert.Single(told);
        Assert.Equal(NotificationKind.Question, one.Kind);
        Assert.Contains("12", one.Title, StringComparison.Ordinal);
        Assert.Contains("“1.xlsx”", one.Text, StringComparison.Ordinal);
        Assert.Same(questions[0], opened!.About);

        // UXR-GEN-004.C2: the same questions wait for a day.
        time.Advance(TimeSpan.FromHours(23));
        await model.UpdateAsync();
        Assert.Single(told);
        time.Advance(TimeSpan.FromHours(1));
        await model.UpdateAsync();
        Assert.Equal(2, told.Count);
    }

    /// <summary>SCR-HOME-02.E3 as in the mockup.</summary>
    [Fact]
    public async Task OneQuestionIsToldWithItsFile()
    {
        using var model = Model((_, _) => Clean with { Questions = [new(QuestionKind.TwoVersions, "Plans/Budget.xlsx", null, null)] });
        var told = Told(model);

        await model.UpdateAsync();

        Assert.Equal("Budget.xlsx has two versions", Assert.Single(told).Title);
    }

    [Fact]
    public async Task AFirstRunThatWaitsIsAQuestion()
    {
        using var model = Model((_, _) => new(RunOutcome.Held, 0, 0, []) { Held = new HeldChanges([], [], []) });
        var told = Told(model);

        await model.UpdateAsync();

        Assert.Equal(NotificationKind.Question, Assert.Single(told).Kind);
        Assert.Contains("“/backup”", told[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ABackupWithAProblemIsToldOnceADay()
    {
        var time = new FakeTime(Now);
        var breaks = false;
        using var model = Model(
            (_, _) => breaks ? throw new InvalidOperationException("0x80070005") : new(RunOutcome.Failed, 0, 0, []), time: time);
        var told = Told(model);

        await model.UpdateAsync();
        breaks = true;
        await model.UpdateAsync();

        Assert.Equal((NotificationKind.LateOrProblem, Texts.NotifyProblemTitle), (Assert.Single(told).Kind, told[0].Title));
        Assert.Contains("“/backup”", told[0].Text, StringComparison.Ordinal);
        time.Advance(TimeSpan.FromDays(1));
        await model.UpdateAsync();
        Assert.Equal(2, told.Count);
    }

    [Fact]
    public async Task ADriveThatWasAwayAndIsUpToDateAgainIsTold()
    {
        var backup = Succeeded();
        backup.Facts = backup.Facts with { Away = [new("/backup")] };
        using var model = Model((_, _) => Clean, backup);
        var told = Told(model);

        backup.Facts = backup.Facts with { Away = [] };
        model.ReadAgain();
        Assert.Empty(told); // that it is back is not on the list
        await model.UpdateAsync();
        await model.UpdateAsync();

        Assert.Equal((NotificationKind.CaughtUp, "/backup"), (Assert.Single(told).Kind, told[0].Title));
    }

    /// <summary>TC-2: an event that is not on the list of UXR-GEN-004.C1.</summary>
    [Fact]
    public async Task OtherEndsOfARunAreNotTold()
    {
        RunResult[] others =
        [
            Clean, new(RunOutcome.CompleteWithSkips, 1, 0, [new("a", SkipReason.Link)]), new(RunOutcome.Stopped, 1, 0, []),
            new(RunOutcome.NotStarted, 0, 0, []) { Away = [new("/original")] }, Clean,
        ];
        var run = 0;
        using var model = Model((_, _) => others[run++], Succeeded());
        var told = Told(model);

        foreach (var _ in others)
        {
            await model.UpdateAsync();
        }

        Assert.Empty(told);
    }
}
