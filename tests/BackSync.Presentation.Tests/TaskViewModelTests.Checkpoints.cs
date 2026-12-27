using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-TASK-01.E6: the checkpoints of a task.</summary>
public sealed partial class TaskViewModelTests
{
    private MemoryCheckpoints? _saved;
    private readonly List<string> _openedFolders = [];
    private readonly List<TaskCheckpoint> _restored = [];

    private MemoryCheckpoints Saved => _saved ??= new(_folders);

    /// <summary>F-CHK-1.AC2: each with its date, files and size, the newest first; it opens in Explorer.</summary>
    [Fact]
    public async Task TheCheckpointsAreListedAndOpen()
    {
        var (page, card, _) = Open(purpose: TaskPurpose.Checkpoint);
        await page.Reading;
        Assert.True(page.HasCheckpointList);
        Assert.Empty(page.Checkpoints);
        Assert.Equal(("Save a checkpoint · Only when I ask", "Save one now", Texts.TaskNever), (page.About, page.RunText, page.Sides[0].RemindAfter));

        await card.UpdateAsync();
        await page.Reading;
        _time.Advance(TimeSpan.FromDays(1));
        _folders[Photos]["two.jpg"] = new("two", TaskCardTests.Now.UtcDateTime);
        await card.UpdateAsync();
        await page.Reading;

        Assert.Equal(["2 files", "1 file"], page.Checkpoints.Select(c => c.Files));
        Assert.All(page.Checkpoints, c => Assert.Contains(c.Size, c.Announcement, StringComparison.Ordinal));
        page.Checkpoints[1].OpenCommand.Execute(null);
        Assert.StartsWith(Copy, Assert.Single(_openedFolders), StringComparison.Ordinal);
    }

    /// <summary>SCR-REST-01.I1: "Get files back" beside a checkpoint begins with that one.</summary>
    [Fact]
    public async Task ACheckpointLeadsToItsFiles()
    {
        var (page, _, stored) = Open(purpose: TaskPurpose.Checkpoint);
        Saved.Add(Copy, stored.Task.Id, TaskCardTests.Now.UtcDateTime);
        await page.ReadCheckpointsAsync();

        page.Checkpoints[0].RestoreCommand.Execute(null);

        Assert.Equal([page.Checkpoints[0].Checkpoint], _restored);
        Assert.Contains(page.Checkpoints[0].Taken, page.Checkpoints[0].RestoreName, StringComparison.Ordinal);
        Assert.Empty(stored.PlacesAway());
        _folders.Remove(Copy);
        Assert.Equal([page.Checkpoints[0].Folder], stored.PlacesAway());
    }

    /// <summary>C7: a checkpoint that lacks files says so in the list as well.</summary>
    [Fact]
    public async Task ACheckpointThatLacksFilesSaysSoInTheList()
    {
        var (page, card, stored) = Open(purpose: TaskPurpose.Checkpoint);
        Saved.Add(Copy, stored.Task.Id, TaskCardTests.Now.UtcDateTime, skipped: 3);

        await page.ReadCheckpointsAsync();

        var shown = Assert.Single(page.Checkpoints);
        Assert.Contains("3 items left out", shown.Files, StringComparison.Ordinal);
        Assert.False(card.IsRunning);
    }

    /// <summary>I2, R-CHK-001.C8: only the user deletes one, after a question that names its date.</summary>
    [Fact]
    public async Task ACheckpointIsDeletedOnlyAfterAQuestion()
    {
        var (page, _, stored) = Open(purpose: TaskPurpose.Checkpoint);
        Saved.Add(Copy, stored.Task.Id, TaskCardTests.Now.UtcDateTime);
        Saved.Add(Copy, stored.Task.Id, TaskCardTests.Now.UtcDateTime.AddDays(-9));
        await page.ReadCheckpointsAsync();
        var old = page.Checkpoints[1];

        old.DeleteCommand.Execute(null);
        Assert.Contains(old.Taken, page.DeleteQuestion, StringComparison.Ordinal);
        Assert.Contains("cannot be brought back", page.DeleteQuestion, StringComparison.Ordinal);
        page.KeepCheckpointCommand.Execute(null);
        Assert.Null(page.DeleteQuestion);
        Assert.Equal(2, page.Checkpoints.Count);

        old.DeleteCommand.Execute(null);
        await page.DeleteCheckpointAsync();

        Assert.Null(page.DeleteQuestion);
        Assert.Equal([old.Checkpoint.Checkpoint.Id], Saved.Deleted);
        Assert.Single(page.Checkpoints);
        Assert.Null(page.Problem);
    }

    /// <summary>What could not be deleted, or was not BackSync's, is told.</summary>
    [Theory]
    [InlineData(CheckpointRemoval.OthersLeft, "did not save")]
    [InlineData(CheckpointRemoval.Unfinished, "could not be deleted completely")]
    public async Task WhatIsLeftOfADeletedCheckpointIsTold(CheckpointRemoval removal, string told)
    {
        var (page, _, stored) = Open(purpose: TaskPurpose.Checkpoint);
        Saved.Add(Copy, stored.Task.Id, TaskCardTests.Now.UtcDateTime);
        Saved.Removal = removal;
        await page.ReadCheckpointsAsync();

        page.Checkpoints[0].DeleteCommand.Execute(null);
        await page.DeleteCheckpointAsync();

        Assert.Contains(told, page.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NothingIsDeletedOnADriveThatIsAway()
    {
        var (page, _, stored) = Open(purpose: TaskPurpose.Checkpoint);
        Saved.Add(Copy, stored.Task.Id, TaskCardTests.Now.UtcDateTime);
        await page.ReadCheckpointsAsync();
        page.Checkpoints[0].DeleteCommand.Execute(null);
        _folders.Remove(Copy);

        await page.DeleteCheckpointAsync();

        Assert.Empty(Saved.Deleted);
        Assert.Contains("is away", page.Problem, StringComparison.Ordinal);
    }

    /// <summary>E7, R-CHK-002: when checkpoints are saved can be changed; there is no reminder to set and nothing to keep.</summary>
    [Fact]
    public async Task ACheckpointTaskIsRepeatedAndNoLonger()
    {
        var (page, card, stored) = Open(purpose: TaskPurpose.Checkpoint);
        Assert.Equal("Save a checkpoint · Only when I ask", page.About);
        Assert.Contains("Save one now", card.Backups[0].Message, StringComparison.Ordinal);
        page.ChangeCommand.Execute(null);
        Assert.False(page.Change!.HasReminders);
        Assert.Equal(["Only when I ask", "Every week", "Every month", "Every 3 months"], page.Change.Modes.Items.Select(m => m.Text));
        Assert.Equal(new TaskTime(TaskMode.OnRequest), page.Change.Modes.Chosen!.Value);

        page.Change.Name = "Pictures";
        page.Change.Modes.Choose(new(TaskMode.Automatic, RepeatEvery.Quarter));
        await page.Change.SaveAsync();

        Assert.Equal(("Pictures", TaskMode.Automatic, (RepeatEvery?)RepeatEvery.Quarter), (stored.Task.Name, stored.Task.Mode, stored.Task.Repeat));
        Assert.Equal("Save a checkpoint · Every 3 months", page.About);
        Assert.Contains("by itself", card.Backups[0].Message, StringComparison.Ordinal);

        page.ChangeCommand.Execute(null);
        Assert.Equal(new TaskTime(TaskMode.Automatic, RepeatEvery.Quarter), page.Change!.Modes.Chosen!.Value);
        page.Change.Modes.Choose(new(TaskMode.OnRequest));
        await page.Change.SaveAsync();

        Assert.Equal((TaskMode.OnRequest, (RepeatEvery?)null), (stored.Task.Mode, stored.Task.Repeat));
        Assert.Equal("Save a checkpoint · Only when I ask", page.About);
    }

    [Fact]
    public void OtherTasksHaveNoCheckpoints()
    {
        var (page, _, _) = Open();
        Assert.False(page.HasCheckpointList);
        page.ChangeCommand.Execute(null);
        Assert.True(page.Change!.HasReminders);
        Assert.Equal(["Automatically", "Only when I ask"], page.Change.Modes.Items.Select(m => m.Text));
    }

    /// <summary>Checkpoints that are only listed; CheckpointTests has the real ones.</summary>
    private sealed class MemoryCheckpoints(MemoryPlaces folders) : ICheckpoints
    {
        private readonly List<(string Root, Checkpoint Checkpoint)> _all = [];

        public List<Guid> Deleted { get; } = [];

        public CheckpointRemoval Removal { get; set; }

        public void Add(string root, Guid task, DateTime takenUtc, int files = 1, int skipped = 0) =>
            _all.Add((root, new(Guid.NewGuid(), task, "Photos", takenUtc, $"Saved/{_all.Count}", files, 1024, skipped)));

        public IReadOnlyList<Checkpoint> List(string root, Guid taskId) =>
            [.. _all.Where(c => c.Root == root && c.Checkpoint.TaskId == taskId).Select(c => c.Checkpoint)];

        public CheckpointContents? Read(string root, Checkpoint checkpoint) => null;

        public string? FolderWith(string root, Checkpoint checkpoint, string path) => null;

        public ICheckpointDraft Begin(string root, Guid taskId, string taskName, DateTimeOffset taken, IReadOnlyList<string> files)
        {
            var saved = $@"{root}\Saved{_all.Count}";
            _ = folders[saved]; // makes it
            return new Draft(saved, contents => Add(root, taskId, taken.UtcDateTime, contents.Files.Count, contents.Skipped.Count));
        }

        public CheckpointRemoval Delete(string root, Checkpoint checkpoint, CancellationToken cancellationToken = default)
        {
            Deleted.Add(checkpoint.Id);
            _all.RemoveAll(c => c.Checkpoint == checkpoint);
            return Removal;
        }

        public bool HasUnfinished(string root, Guid taskId) => false;

        public void RemoveUnfinished(string root, Guid taskId, CancellationToken cancellationToken)
        {
        }

        private sealed class Draft(string root, Action<CheckpointContents> finish) : ICheckpointDraft
        {
            public string Root => root;

            public void Protect(string path)
            {
            }

            public void Finish(CheckpointContents contents) => finish(contents);

            public void Discard()
            {
            }
        }
    }
}
