using BackSync.Core;

namespace BackSync.Presentation.Tests;

/// <content>SCR-TASK-01.E4: "Show me first", on folders that exist only in memory.</content>
public sealed partial class TaskViewModelTests
{
    private readonly List<PreviewViewModel> _previews = [];

    /// <summary>R-RUN-003.C1, C3: the look changes nothing, and what comes after it is copied too.</summary>
    [Fact]
    public async Task ShowMeFirstChangesNothingAndTheRunAfterItLooksAgain()
    {
        var (page, card, _) = Open();
        Assert.True(page.HasPreview);

        page.PreviewCommand.Execute(null);
        using var preview = Assert.Single(_previews);
        await preview.Working;
        Assert.Equal("Copy one.jpg to “D:\\Photos”", Assert.Single(preview.Rows).Announcement);
        Assert.Empty(_folders[Copy]);
        Assert.Equal("Never", Assert.Single(page.Sides).Updated);

        _folders[Photos]["two.jpg"] = new("two", TaskCardTests.Now.UtcDateTime);
        preview.Run();
        Assert.True(SpinWait.SpinUntil(() => !card.IsRunning && _folders[Copy].ContainsKey("two.jpg"), TimeSpan.FromSeconds(10)));
        Assert.True(_folders[Copy].ContainsKey("one.jpg"));

        page.PreviewCommand.Execute(null);
        using var after = _previews[1];
        await after.Working;
        Assert.Equal(Texts.PreviewAgree, after.Note);
    }

    /// <summary>To start the run from the preview is no answer to what it would ask.</summary>
    [Fact]
    public async Task DoThisNowAnswersNoQuestion()
    {
        _folders[Copy]["mine.jpg"] = new("mine", TaskCardTests.Now.UtcDateTime);
        var (page, card, _) = Open();

        page.PreviewCommand.Execute(null);
        using var preview = Assert.Single(_previews);
        await preview.Working;
        Assert.NotNull(Assert.Single(preview.Parts).Asks);
        preview.Run();
        Assert.True(SpinWait.SpinUntil(() => !card.IsRunning && card.Status == LinkStatus.NeedsYou, TimeSpan.FromSeconds(10)));

        Assert.Equal(["mine.jpg"], _folders[Copy].Keys);
    }

    [Fact]
    public void CheckpointsHaveNoPreview()
    {
        var (page, _, _) = Open(purpose: TaskPurpose.Checkpoint);
        Assert.False(page.HasPreview);
        Assert.False(page.PreviewCommand.CanExecute(null));
    }
}
