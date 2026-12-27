using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>DLG-TASK-01, R-RUN-003.C2: what the preview says about what a run would do.</summary>
public sealed class PreviewViewModelTests
{
    private const string Pictures = @"C:\Pictures";
    private const string Home = @"D:\Pictures";

    private static readonly RunPreview Known = new(PreviewState.Known);

    private int _runs;

    /// <summary>E1, E2, A1.</summary>
    [Fact]
    public async Task EveryKindIsCountedAndListed()
    {
        using var preview = Open(new DestinationPreview(Guid.NewGuid(), Home, Known with
        {
            Steps =
            [
                new(PreviewAct.SetTime, "date.jpg", Side.B, 5),
                new(PreviewAct.CreateFolder, "2026", Side.B, 0),
                new(PreviewAct.Copy, "2026/one.jpg", Side.B, 1024),
                new(PreviewAct.Copy, "2026/two.jpg", Side.B, 2048),
                new(PreviewAct.Replace, "three.jpg", Side.A, 1024),
                new(PreviewAct.Compare, "same.jpg", Side.B, 9),
                new(PreviewAct.RemoveFile, "old/four.jpg", Side.B, 512),
                new(PreviewAct.RemoveFolder, "old", Side.B, 0),
            ],
            Skipped = [new("2026/link", SkipReason.Link)],
            Questions = [new SyncQuestion(QuestionKind.TwoVersions, "Budget.xlsx", null, null)],
            Room = [new(Side.B, 3072, 0)],
        }));
        await preview.Working;

        var part = Assert.Single(preview.Parts);
        Assert.Equal(
            "2 files will be copied (3 KB) · 1 replaced (1 KB) · 1 removed (1 KB) · 1 asked about · 1 compared · 1 left as they are · folders and dates: 3",
            part.Counts);
        Assert.Null(part.Folder);
        Assert.Contains(@"at most 3 KB of room in “D:\Pictures”", part.More, StringComparison.Ordinal);
        Assert.StartsWith(Texts.PreviewComparedAbout, part.More, StringComparison.Ordinal);
        Assert.Equal(
        [
            @"Correct the date of date.jpg in “D:\Pictures”",
            @"Make the folder 2026 in “D:\Pictures”",
            @"Copy 2026\one.jpg to “D:\Pictures”",
            @"Copy 2026\two.jpg to “D:\Pictures”",
            @"Replace three.jpg in “C:\Pictures”",
            "Compare same.jpg in both folders",
            @"Remove old\four.jpg from “D:\Pictures”",
            @"Remove the folder old from “D:\Pictures”",
            "Ask about Budget.xlsx in both folders",
            $@"Leave as it is: 2026\link. {Texts.SkipLink}",
        ], preview.Rows.Select(r => r.Announcement));
        Assert.Equal("Replaced and removed files can be brought back for 30 days.", preview.Kept);
        Assert.Equal((false, null, true), (preview.IsWorking, preview.Progress, preview.CanRun));
    }

    /// <summary>E2: only the kinds that occur can be chosen, each with its number.</summary>
    [Fact]
    public async Task TheListIsFilteredByWhatWouldHappen()
    {
        using var preview = Open(new DestinationPreview(Guid.NewGuid(), Home, Known with
        {
            Steps = [new(PreviewAct.Copy, "a", Side.B, 1), new(PreviewAct.RemoveFile, "b", Side.B, 1), new(PreviewAct.Copy, "c", Side.B, 1)],
        }));
        await preview.Working;

        Assert.Equal(["Everything (3)", "Copy (2)", "Remove (1)"], preview.Filters!.Items.Select(f => f.Text));
        Assert.Equal(["a", "b", "c"], preview.Rows.Select(r => r.File));
        var told = 0;
        preview.PropertyChanged += (_, _) => told++;
        preview.Filters.Choose(PreviewKind.Copy);
        Assert.Equal(["a", "c"], preview.Rows.Select(r => r.File));
        Assert.Equal(1, told);
    }

    /// <summary>S2.</summary>
    [Fact]
    public async Task WhenNothingIsToBeDoneThereIsNothingToStart()
    {
        using var agree = Open(new DestinationPreview(Guid.NewGuid(), Home, Known));
        await agree.Working;
        Assert.Equal(("Both sides already agree", false, false, null), (agree.Note, agree.CanRun, agree.HasRows, agree.Kept));

        using var skips = Open(new DestinationPreview(Guid.NewGuid(), Home, Known with { Skipped = [new("x", SkipReason.Unreadable)] }));
        await skips.Working;
        Assert.Equal(("Nothing would be changed.", false, true), (skips.Note, skips.CanRun, skips.HasRows));
        skips.Run();
        Assert.Equal(0, _runs);
    }

    /// <summary>What a run would ask first is not shown as if it would be done.</summary>
    [Fact]
    public async Task WhatIsAskedFirstIsSaidInsteadOfDone()
    {
        FileEntry file = new("a.jpg", false, 4, default), other = new("b.jpg", false, 4, default);
        using var first = Open(new DestinationPreview(Guid.NewGuid(), Home, new(PreviewState.Asks) { First = new([file], [other], []) }));
        await first.Working;
        var part = Assert.Single(first.Parts);
        Assert.Equal(@"The folder “D:\Pictures” already holds files. To replace: 1, to remove: 1. " + Texts.PreviewAsks, part.Asks);
        Assert.Equal("2 files will be asked about", part.Counts);
        Assert.All(first.Rows, r => Assert.Equal(PreviewKind.Ask, r.Kind));
        Assert.Null(first.Kept);
        Assert.True(first.CanRun);

        using var large = Open(new DestinationPreview(Guid.NewGuid(), Home, new(PreviewState.Asks)
        {
            Large = [new LargeChange(Side.A, [new ChangedFile(file, null)], [], 1, 0, true)],
        }));
        await large.Working;
        Assert.StartsWith(@"“C:\Pictures” is empty.", Assert.Single(large.Parts).Asks, StringComparison.Ordinal);
        Assert.Equal(@"Ask about a.jpg in “D:\Pictures”", Assert.Single(large.Rows).Announcement);

        using var match = Open(TaskPurpose.Same, new DestinationPreview(Guid.NewGuid(), Home, new(PreviewState.Asks)
        {
            Match = new([], [file], [], [new(QuestionKind.TwoVersions, "b.jpg", other, other)], [], []),
        }));
        await match.Working;
        Assert.Equal(
            @"Both folders already hold files. The same: 0, only in “C:\Pictures”: 1, only in “D:\Pictures”: 0, different: 1. " + Texts.PreviewAsksBoth,
            Assert.Single(match.Parts).Asks);
        Assert.Equal("b.jpg", Assert.Single(match.Rows).File);
    }

    /// <summary>One drive that is away does not hide what is known of the other, and what is not known is not called done.</summary>
    [Fact]
    public async Task WhatIsNotKnownIsSaid()
    {
        var error = new IOException("made up");
        using var preview = Open(
            new DestinationPreview(Guid.NewGuid(), Home, new(PreviewState.Away)) { Away = [new(Home)] },
            new DestinationPreview(Guid.NewGuid(), @"E:\", null, error),
            new DestinationPreview(Guid.NewGuid(), @"F:\", Known with
            {
                Steps = [new(PreviewAct.Copy, "a", Side.B, 2048)],
                Room = [new(Side.B, 2048, 1024)],
            }));
        await preview.Working;

        Assert.Equal([Home, @"E:\", @"F:\"], preview.Parts.Select(p => p.Folder));
        Assert.Equal(
        [
            Texts.PreviewAway.With(Home), Texts.PreviewFailed.With(@"E:\"), Texts.PreviewNoRoom.With(@"F:\", "1 KB"),
        ], preview.Parts.Select(p => p.Problem));
        Assert.Equal([error], preview.Errors);
        Assert.Equal([null, null, "1 file will be copied (2 KB)"], preview.Parts.Select(p => p.Counts));

        using var away = Open(new DestinationPreview(Guid.NewGuid(), Home, new(PreviewState.Away)));
        await away.Working;
        Assert.Equal((false, null), (away.CanRun, away.Note));

        using var broken = Open(TaskPurpose.Backup, (_, _, _) => throw error);
        await broken.Working;
        Assert.Equal(Texts.PreviewFailed.With("Pictures"), Assert.Single(broken.Parts).Problem);
    }

    /// <summary>S1, I2: it says how far it is, and it can be stopped and closed at any time.</summary>
    [Fact]
    public async Task ItCanBeStoppedAndClosedWhileItWorks()
    {
        using ManualResetEventSlim reading = new();
        List<string?> shown = [];
        PreviewViewModel? preview = null;
        preview = Open(TaskPurpose.Backup, (progress, waits, stop) =>
        {
            SpinWait.SpinUntil(() => preview is not null);
            waits(true);
            shown.Add(preview!.Progress);
            waits(false);
            shown.Add(preview.Progress);
            progress.Report(new RunProgress(1, 4));
            shown.Add(preview.Progress);
            reading.Set();
            stop.WaitHandle.WaitOne();
            return [new(Guid.NewGuid(), Home, new(PreviewState.Stopped))];
        });
        reading.Wait();
        Assert.Equal([Texts.PreviewWaiting, Texts.PreviewComparing, "Reading files to compare them: 1 of 4"], shown);
        Assert.True(preview.IsWorking);

        preview.StopCommand.Execute(null);
        Assert.False(preview.StopCommand.CanExecute(null));
        await preview.Working;
        Assert.Equal((Texts.PreviewStopped, false, false), (preview.Note, preview.CanRun, preview.IsWorking));
        Assert.Empty(preview.Parts);

        var closed = Open(TaskPurpose.Backup, (_, _, stop) =>
        {
            stop.WaitHandle.WaitOne();
            return [];
        });
        closed.Dispose();
        await closed.Working.WaitAsync(TimeSpan.FromSeconds(10));
        preview.Dispose();
    }

    /// <summary>E3.</summary>
    [Fact]
    public async Task DoThisNowRunsTheTask()
    {
        using var preview = Open(new DestinationPreview(Guid.NewGuid(), Home, Known with { Steps = [new(PreviewAct.Copy, "a", Side.B, 1)] }));
        preview.Run();
        await preview.Working;
        Assert.Equal(0, _runs);

        preview.Run();
        Assert.True(SpinWait.SpinUntil(() => _runs == 1, TimeSpan.FromSeconds(10)));
    }

    private PreviewViewModel Open(params DestinationPreview[] all) => Open(TaskPurpose.Backup, all);

    private PreviewViewModel Open(TaskPurpose purpose, params DestinationPreview[] all) => Open(purpose, (_, _, _) => all);

    private PreviewViewModel Open(
        TaskPurpose purpose, Func<IProgress<RunProgress>, Action<bool>, CancellationToken, IReadOnlyList<DestinationPreview>> look) =>
        TaskCardTests.WithoutContext(() => new PreviewViewModel(
            new TaskCard(
                (_, _, _) =>
                {
                    _runs++;
                    return [];
                }, look => [new TaskCardTests.BackupFacts(new FakeTime(TaskCardTests.Now)).Read(look)], Pictures, "", new FakeTime(TaskCardTests.Now), setup: new("Pictures", purpose, 30)), look));
}
