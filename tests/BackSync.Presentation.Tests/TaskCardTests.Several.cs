using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>Home with two drives (R-BAK-002, SCR-HOME-01.E2).</summary>
public partial class TaskCardTests
{
    private static TaskCard Several(
        FakeTime time, BackupFacts[] backups, OneRun[] runs, Action<Guid, HeldChanges>? agree = null, LargeChangeAnswers? large = null,
        Action<Guid>? tryAgain = null, CardSetup? setup = null)
    {
        return WithoutContext(() => new TaskCard(
            (progress, cancel, ended) =>
            {
                var all = new List<DestinationRun>();
                foreach (var (backup, run) in backups.Zip(runs))
                {
                    all.Add(backup.RunOne(run, progress, cancel));
                    ended(all[^1]);
                }

                return all;
            },
            look => [.. backups.Select(b => b.Read(look))], "/original", "/backup", time,
            id => backups.Single(b => b.Id == id).Reminded(), null, agree, large: large, setup: setup, tryAgain: tryAgain));
    }

    private static BackupFacts Drive(FakeTime time, string folder, int daysAgo)
    {
        var backup = new BackupFacts(time, folder);
        var ended = Now.UtcDateTime.AddDays(-daysAgo);
        backup.Facts = backup.Facts with { LastSuccessUtc = ended, LastRun = backup.Ended(RunOutcome.Complete) with { EndedUtc = ended } };
        return backup;
    }

    /// <summary>F-BAK-2.AC1: the connected drive is updated, the other is shown as away with its last date.</summary>
    [Fact]
    public async Task OneDriveIsUpdatedAndTheOtherIsAwayWithItsDate()
    {
        var time = new FakeTime(Now);
        var away = new RunResult(RunOutcome.NotStarted, 0, 0, []) { Away = [new("Office")] };
        (LinkStatus First, LinkStatus Second, string Home)? during = null;
        TaskCard? shown = null;
        using var model = Several(time, [Drive(time, "Office", 3), Drive(time, "Home", 1)],
        [
            (_, _) => away,
            (progress, _) =>
            {
                progress.Report(new RunProgress(1, 4));
                during = (shown!.Backups[0].Status, shown.Backups[1].Status, shown.StatusText);
                return Clean;
            },
        ]);
        shown = model;
        var lines = model.Backups;

        await model.UpdateAsync();

        Assert.Equal((LinkStatus.Away, LinkStatus.Working), (during!.Value.First, during.Value.Second));
        Assert.Contains("1", during.Value.Home, StringComparison.Ordinal);
        Assert.Same(lines, model.Backups);
        Assert.Equal([("Office", LinkStatus.Away), ("Home", LinkStatus.UpToDate)], lines.Select(b => (b.Folder, b.Status)));
        Assert.Contains("23", lines[0].StatusText, StringComparison.Ordinal);
        Assert.Contains("“Office”", lines[0].Message, StringComparison.Ordinal);
        Assert.Null(lines[1].Message);
        Assert.Equal((LinkStatus.Away, lines[0].StatusText), (model.Status, model.StatusText));
    }

    /// <summary>R-BAK-001.C9: each drive asks for itself, and its button answers for it alone.</summary>
    [Fact]
    public async Task AnAnswerIsForOneDrive()
    {
        var time = new FakeTime(Now);
        var held = new RunResult(RunOutcome.Held, 0, 0, [])
        {
            Held = new HeldChanges([new("a", false, 1, DateTime.UnixEpoch)], [], []),
        };
        List<Guid> agreed = [];
        BackupFacts[] drives = [Drive(time, "Home", 1), Drive(time, "Office", 1)];
        using var model = Several(
            time, drives, [.. drives.Select(d => (OneRun)((_, _) => agreed.Contains(d.Id) ? Clean : held))],
            (id, _) => agreed.Add(id));
        await model.UpdateAsync();
        Assert.All(model.Backups, b => Assert.Contains($"“{b.Folder}”", b.Message, StringComparison.Ordinal));

        await model.Backups[1].AnswerAsync();

        Assert.Equal([drives[1].Id], agreed);
        Assert.Equal([LinkStatus.NeedsYou, LinkStatus.UpToDate], model.Backups.Select(b => b.Status));
        Assert.True(model.Backups[0].AnswerCommand.CanExecute(null));
        Assert.False(model.Backups[1].AnswerCommand.CanExecute(null));
        Assert.Equal(LinkStatus.NeedsYou, model.Status);
    }

    /// <summary>R-BAK-002.C2: an error on one drive is told there, and the other is up to date.</summary>
    [Fact]
    public async Task AnErrorIsShownAtItsDrive()
    {
        var time = new FakeTime(Now);
        using var model = Several(time, [Drive(time, "Home", 1), Drive(time, "Office", 1)],
            [(_, _) => throw new InvalidOperationException("0x80070005"), (_, _) => Clean]);

        await model.UpdateAsync();

        Assert.Equal([LinkStatus.Problem, LinkStatus.UpToDate], model.Backups.Select(b => b.Status));
        Assert.Contains("“Home”", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Equal(LinkStatus.Problem, model.Overall);
    }

    /// <summary>F-BAK-2.AC4, R-BAK-002.C1: each drive is late by its own time, and told for itself.</summary>
    [Fact]
    public void EachDriveIsLateByItsOwnTime()
    {
        var time = new FakeTime(Now);
        var (home, office) = (Drive(time, "Home", 8), Drive(time, "Office", 40));
        office.Facts = office.Facts with { RemindDays = 45 };
        List<string> told = [];
        using var model = Several(time, [home, office], [(_, _) => Clean, (_, _) => Clean]);
        model.Notifier.Due += (_, e) => told.Add(e.Text);

        model.Start();
        time.Advance(TimeSpan.Zero);

        Assert.Contains("“Home”", Assert.Single(told), StringComparison.Ordinal);
        Assert.DoesNotContain("Office", HomeOf(model).Notice, StringComparison.Ordinal);
        Assert.Equal([LinkStatus.Late, LinkStatus.UpToDate], model.Backups.Select(b => b.Status));

        told.Clear();
        time.Advance(TimeSpan.FromDays(5) + TimeSpan.FromHours(1));
        Assert.Single(told, t => t.Contains("“Office”", StringComparison.Ordinal));
        Assert.Contains("“Home”", HomeOf(model).Notice, StringComparison.Ordinal);
        Assert.Contains("“Office”", HomeOf(model).Notice, StringComparison.Ordinal);
    }
}
