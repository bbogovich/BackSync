using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>The card of a checkpoint task (SCR-HOME-01.E2, I2).</summary>
public partial class TaskCardTests
{
    private static readonly CardSetup Checkpoints = new("Photos", TaskPurpose.Checkpoint, 30);

    private static (TaskCard Card, FakeTime Time) CheckpointCard(OneRun run, bool isSaved = true, Action<Guid>? tryAgain = null)
    {
        var time = new FakeTime(Now);
        var drive = Drive(time, "Home", 400);
        drive.Facts = drive.Facts with { RemindDays = null };
        if (!isSaved)
        {
            drive.Facts = drive.Facts with { LastSuccessUtc = null, LastRun = null };
        }

        return (Several(time, [drive], [run], tryAgain: tryAgain, setup: Checkpoints), time);
    }

    /// <summary>It says when the last one was saved: that is no promise about the files as they are now.</summary>
    [Fact]
    public async Task ACheckpointCardSaysWhenTheLastOneWasSaved()
    {
        var (card, _) = CheckpointCard((_, _) => Clean);
        using var model = card;
        Assert.Equal(("Save a checkpoint", "Save one now", "Checkpoints on"), (model.Purpose, model.UpdateText, model.SecondLabel));
        Assert.StartsWith("Last checkpoint ", model.StatusText, StringComparison.Ordinal);
        Assert.Equal(LinkStatus.UpToDate, model.Status); // 400 days after the last, and nobody is reminded
        Assert.Contains("never deletes one by itself", model.Rules, StringComparison.Ordinal);

        await model.UpdateAsync();

        Assert.StartsWith("Last checkpoint today", model.StatusText, StringComparison.Ordinal);
        Assert.DoesNotContain("p to date", model.StatusText, StringComparison.Ordinal);
    }

    [Fact]
    public void BeforeTheFirstThereIsNoCheckpoint()
    {
        var (card, _) = CheckpointCard((_, _) => Clean, isSaved: false);
        using var model = card;
        Assert.Equal("No checkpoint yet", model.StatusText);
        Assert.Contains("Save one now", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.DoesNotContain("backup", model.Backups[0].Message, StringComparison.Ordinal);
    }

    /// <summary>R-CHK-001.C7: one that lacks files says so. Trying again would save another whole one, so nothing does.</summary>
    [Fact]
    public async Task ACheckpointThatLacksFilesSaysSoAndIsNotRepeated()
    {
        List<Guid> again = [];
        var (card, time) = CheckpointCard(
            (_, _) => new RunResult(RunOutcome.CompleteWithSkips, 9, 0, [new("open.docx", SkipReason.InUse)]), tryAgain: again.Add);
        using var model = card;

        await model.UpdateAsync();
        time.Advance(TimeSpan.FromHours(1));

        Assert.Empty(again);
        Assert.Contains("without 1 item", model.StatusText, StringComparison.Ordinal);
        Assert.Contains("“open.docx” is not in the last checkpoint", model.Backups[0].Message, StringComparison.Ordinal);
        Assert.Contains("Save one now", model.Backups[0].Message, StringComparison.Ordinal);
    }

    /// <summary>R-CHK-001.C6: what was cut off is no checkpoint, and nothing of it is said to be kept.</summary>
    [Theory]
    [InlineData(RunOutcome.Stopped, 0)]
    [InlineData(RunOutcome.Failed, 0)]
    [InlineData(RunOutcome.Failed, 5000)]
    public async Task ACheckpointThatWasCutOffDoesNotCount(RunOutcome outcome, long missing)
    {
        var (card, _) = CheckpointCard((_, _) => new RunResult(outcome, 4, 0, []) { MissingBytes = missing });
        using var model = card;

        await model.UpdateAsync();

        var message = model.Backups[0].Message!;
        Assert.DoesNotContain("kept", message, StringComparison.Ordinal);
        Assert.DoesNotContain("Update now", message, StringComparison.Ordinal);
        Assert.Contains("Save one now", message, StringComparison.Ordinal);
        Assert.Null(model.Backups[0].AnswerText); // F-CHK-1.AC5: no earlier one is offered to make room
    }

    /// <summary>"Update everything now" brings folders up to date; a checkpoint would fill the drive with one more full copy.</summary>
    [Fact]
    public async Task UpdatingEverythingSavesNoCheckpoint()
    {
        var saved = 0;
        var (card, time) = CheckpointCard((_, _) =>
        {
            saved++;
            return Clean;
        });
        using var home = WithoutContext(() => new HomeViewModel([card], time));

        Assert.False(home.UpdateCommand.CanExecute(null));
        await home.UpdateAllAsync();

        Assert.Equal(0, saved);
    }
}
