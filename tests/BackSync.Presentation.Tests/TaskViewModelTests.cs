using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-TASK-01: the page of a task, on folders and drives that exist only in memory.</summary>
public sealed partial class TaskViewModelTests : IDisposable
{
    private const string Photos = @"C:\Photos";
    private const string Copy = @"D:\Photos";
    private const string Elements = @"E:\";

    private readonly FakeTime _time = new(TaskCardTests.Now);
    private readonly MemoryPlaces _folders = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly List<DriveDialogViewModel> _asked = [];
    private readonly PlaceRegistry _places;
    private readonly DriveWork _work;
    private readonly SyncEngine _engine;
    private readonly TaskSetup _setup;
    private readonly Scheduler _scheduler;
    private string? _format;
    private bool _namesDrive = true;
    private HomeViewModel? _home;

    public TaskViewModelTests()
    {
        foreach (var folder in new[] { @"C:\", @"D:\", Photos, Copy, Elements })
        {
            _ = _folders[folder];
        }

        _partitions.Connected.Add(new Partition(Elements, "Elements", "P1", "H1", null, "NTFS", 4));
        _folders[Photos]["one.jpg"] = new("one", TaskCardTests.Now.UtcDateTime);
        var drives = new DriveRegistry(_store, _partitions, _folders, _folders, _time);
        _places = new PlaceRegistry(_store, _folders, _folders, new FakeLetters(), drives, _time);
        _work = new DriveWork(drives, new FakeRemoval([]), _time);
        _engine = new SyncEngine(_folders, _folders, new FakeRoom(() => null, _ => _format), _time);
        _setup = new TaskSetup(_store, _places, drives, _work, _folders, _engine, _time);
        _scheduler = new Scheduler(_store, _places, _work, new FakePower(), _time);
    }

    public void Dispose()
    {
        _home?.Dispose();
        _scheduler.Dispose();
        _store.Dispose();
    }

    /// <summary>E1, E2, S2: what the task is, and how each of its folders stands.</summary>
    [Fact]
    public async Task ThePageSaysWhatTheTaskIsAndHowItsFoldersStand()
    {
        var (page, card, _) = Open();
        Assert.Equal(("Photos", "Keep a backup up to date · Automatically"), (page.Name, page.About));
        Assert.Equal("Never", Assert.Single(page.Sides).Updated);

        await card.UpdateAsync();

        Assert.Equal(card.StatusText, page.StatusText);
        Assert.Equal((Photos, "Connected"), (page.Original.Folder, page.Original.State));
        var side = Assert.Single(page.Sides);
        Assert.Equal((Copy, "Connected", "7 days"), (side.Folder, side.State, side.RemindAfter));
        Assert.StartsWith("Today, ", side.Updated, StringComparison.Ordinal);
        Assert.Empty(page.Skipped);
        Assert.False(page.HasSkipped);
    }

    [Fact]
    public async Task AFolderThatIsNotThereIsShownAsAway()
    {
        var (page, card, stored) = Open();
        await card.UpdateAsync();
        _folders.Remove(Copy);
        _ = stored.Facts(look: true);
        card.ReadAgain();

        Assert.StartsWith("Away since", Assert.Single(page.Sides).State, StringComparison.Ordinal);
        Assert.Equal("Connected", page.Original.State);
    }

    /// <summary>E3, S1: the same button starts and stops the run, and the file that is copied is named.</summary>
    [Fact]
    public async Task TheButtonStopsTheRunThatIsGoingOn()
    {
        using ManualResetEventSlim copying = new(), goOn = new();
        _folders.BeforeCopy = _ =>
        {
            copying.Set();
            goOn.Wait();
        };
        var (page, card, _) = Open();
        Assert.Equal("Update now", page.RunText);

        page.RunCommand.Execute(null);
        copying.Wait();
        Assert.Equal((true, "Stop"), (page.IsRunning, page.RunText));

        page.RunCommand.Execute(null);
        Assert.False(page.RunCommand.CanExecute(null));
        goOn.Set();
        Assert.True(await Task.Run(() => card.StopAndWait(TimeSpan.FromSeconds(10))));
    }

    /// <summary>E5: each file that was not copied, with the reason in words.</summary>
    [Fact]
    public async Task WhatWasNotCopiedIsListedWithTheReason()
    {
        _folders.BeforeCopy = _ => throw new FileInUseException(new IOException("made up"));
        var (page, card, _) = Open();

        await card.UpdateAsync();

        Assert.True(page.HasSkipped);
        var file = Assert.Single(page.Skipped);
        Assert.Equal(("one.jpg", "It is open in another program."), (file.Path, file.Why));
        Assert.NotEmpty(file.WhatToDo);
    }

    /// <summary>The files are known for as long as BackSync runs; afterwards the page says how to see them.</summary>
    [Fact]
    public async Task AfterARestartThePageSaysHowToSeeWhatWasNotCopied()
    {
        _folders.BeforeCopy = _ => throw new FileInUseException(new IOException("made up"));
        var (_, card, stored) = Open();
        await card.UpdateAsync();

        var (page, _, _) = Open(stored);

        Assert.Empty(page.Skipped);
        Assert.Contains("Update now", page.SkippedBefore, StringComparison.Ordinal);
    }

    /// <summary>Every reason has its own words; none is left to a default that says nothing.</summary>
    [Theory]
    [InlineData(TaskPurpose.Backup)]
    [InlineData(TaskPurpose.Checkpoint)]
    public void EveryReasonIsExplained(TaskPurpose purpose)
    {
        var setup = new CardSetup("Photos", purpose, 30);
        var all = Enum.GetValues<SkipReason>().Select(r => new SkippedFile(new SkippedPath("a:b.txt", r), isTriedAgain: false, setup)).ToList();

        Assert.All(all, f => Assert.False(string.IsNullOrWhiteSpace(f.Why) || string.IsNullOrWhiteSpace(f.WhatToDo)));
        Assert.Equal(all.Count, all.Select(f => f.Why).Distinct().Count());
        Assert.Equal(purpose == TaskPurpose.Checkpoint, all.All(f => !f.WhatToDo.Contains("pdate", StringComparison.Ordinal)));
    }

    /// <summary>F-RUN-2.C2: one task is paused and goes on, and the others are not touched.</summary>
    [Fact]
    public async Task ATaskCanBePaused()
    {
        var (page, card, stored) = Open();
        await card.UpdateAsync();
        Assert.Equal((false, "Pause this task"), (page.IsPaused, page.PauseText));

        await page.PauseOrContinueAsync();

        Assert.True(stored.Task.Paused);
        Assert.Equal((true, "Continue", LinkStatus.Paused), (page.IsPaused, page.PauseText, card.Status));
        Assert.False(_scheduler.IsPaused);

        await page.PauseOrContinueAsync();
        Assert.Equal((false, false), (stored.Task.Paused, page.IsPaused));
    }

    /// <summary>E7, E1: nothing changes before it is saved.</summary>
    [Fact]
    public async Task ATaskIsChanged()
    {
        var (page, card, stored) = Open();
        page.ChangeCommand.Execute(null);
        var form = page.Change!;
        Assert.Equal(("Photos", new TaskTime(TaskMode.Automatic), 30, 7),
            (form.Name, form.Modes.Chosen!.Value, form.KeepDays.Chosen!.Value, Assert.Single(form.Reminders).Days.Chosen!.Value));

        form.Name = " Holidays ";
        form.Modes.Choose(new(TaskMode.OnRequest));
        form.KeepDays.Choose(90);
        form.Reminders[0].Days.Choose(14);
        Assert.Equal(("Photos", TaskMode.Automatic), (stored.Task.Name, stored.Task.Mode));

        await form.SaveAsync();

        var task = stored.Task;
        Assert.Equal(("Holidays", TaskMode.OnRequest, 90, 14), (task.Name, task.Mode, task.KeepDays, task.Links[0].RemindDays));
        Assert.Null(page.Change);
        Assert.Equal(("Holidays", "Keep a backup up to date · Only when I ask", "14 days"), (page.Name, page.About, page.Sides[0].RemindAfter));
        Assert.Equal("Holidays", card.Name);
        Assert.Contains("90", card.Rules, StringComparison.Ordinal);
    }

    [Fact]
    public void CancellingChangesNothing()
    {
        var (page, _, stored) = Open();
        var before = stored.Task;
        page.RenameCommand.Execute(null);
        Assert.True(page.Change!.IsRename);
        page.Change.Name = "Other";

        page.Change.CancelCommand.Execute(null);

        Assert.Null(page.Change);
        Assert.Equal((before.Name, "Photos"), (stored.Task.Name, page.Name));
    }

    [Fact]
    public void ANameIsNeeded()
    {
        var (page, _, _) = Open();
        page.RenameCommand.Execute(null);

        page.Change!.Name = "  ";

        Assert.False(page.Change.SaveCommand.CanExecute(null));
    }

    /// <summary>R-CPY-002.C4 and C9: 0 is warned of, and so is a time that lets kept files go.</summary>
    [Theory]
    [InlineData(0, "cannot be brought back")]
    [InlineData(7, "longer than 7 days")]
    [InlineData(30, null)]
    [InlineData(90, null)]
    public void KeepingLessIsWarnedOfBeforeItIsSaved(int days, string? warning)
    {
        var (page, _, _) = Open();
        page.ChangeCommand.Execute(null);

        page.Change!.KeepDays.Choose(days);

        if (warning is null)
        {
            Assert.Null(page.Change.KeepWarning);
        }
        else
        {
            Assert.Contains(warning, page.Change.KeepWarning, StringComparison.Ordinal);
        }
    }

    /// <summary>A number that the lists do not have stays when something else is changed.</summary>
    [Fact]
    public async Task OwnNumbersStay()
    {
        var (_, _, stored) = Open();
        stored.Change(t => t with { KeepDays = 45, Links = [.. t.Links.Select(l => l with { RemindDays = 10 })] });
        var (page, _, _) = Open(stored);
        page.ChangeCommand.Execute(null);
        page.Change!.Name = "Other";

        await page.Change.SaveAsync();

        Assert.Equal(("Other", 45, 10), (stored.Task.Name, stored.Task.KeepDays, stored.Task.Links[0].RemindDays));
    }

    [Fact]
    public async Task AChangeThatCannotBeSavedIsTold()
    {
        var (page, _, stored) = Open();
        page.ChangeCommand.Execute(null);
        page.Change!.Name = "Other";
        _store.BeforeWrite = () => throw new IOException("made up");

        await page.Change.SaveAsync();

        Assert.Equal((Texts.NotSavedProblem.Text, "Photos"), (page.Change?.Problem, stored.Task.Name));
        _store.BeforeWrite = null;
    }

    /// <summary>E7 "Add another drive": the drive is named, its own folder is made, and nothing happens before "Add".</summary>
    [Fact]
    public async Task ADriveIsAdded()
    {
        var (page, card, stored) = Open();
        page.AddDriveCommand.Execute(null);
        var adding = page.Adding!;
        Assert.False(adding.AddCommand.CanExecute(null));

        adding.Folder.Path = Elements;
        await adding.Looking;
        Assert.Equal((@"E:\Photos", null, true), (adding.Folder.Path, adding.Folder.Error, adding.AddCommand.CanExecute(null)));
        Assert.Single(_asked);
        Assert.Single(stored.Task.Links);
        Assert.False(_folders.IsPresent(@"E:\Photos"));

        await adding.AddAsync();

        Assert.Null(page.Adding);
        Assert.Equal(2, stored.Task.Links.Count);
        Assert.Equal(45, stored.Task.Links[1].RemindDays); // the user said it is kept somewhere else
        Assert.Equal("Home drive", _store.GetDrives().Single().Name);
        Assert.Equal(2, card.Backups.Count);
        Assert.Equal(2, page.Sides.Count);

        await card.UpdateAsync();
        Assert.Equal("one", _folders[@"E:\Photos"]["one.jpg"]!.Contents);
    }

    [Fact]
    public async Task ADriveThatIsNotNamedIsNotAdded()
    {
        _namesDrive = false;
        var (page, _, stored) = Open();
        page.AddDriveCommand.Execute(null);

        page.Adding!.Folder.Path = Elements;
        await page.Adding.Looking;

        Assert.True(page.Adding.Folder.NeedsName);
        Assert.False(page.Adding.AddCommand.CanExecute(null));
        Assert.Single(stored.Task.Links);
        Assert.Single(_asked); // once, not again and again
    }

    [Theory]
    [InlineData(Copy)]
    [InlineData(Photos)]
    [InlineData(@"C:\Nowhere")]
    public async Task AFolderThatCannotBeUsedIsRefusedWithTheReason(string folder)
    {
        var (page, _, _) = Open();
        page.AddDriveCommand.Execute(null);

        page.Adding!.Folder.Path = folder;
        await page.Adding.Looking;

        Assert.NotNull(page.Adding.Folder.Error);
        Assert.False(page.Adding.AddCommand.CanExecute(null));
    }

    [Fact]
    public async Task ADriveThatCannotHoldAFileOfTheTaskIsRefused()
    {
        _folders[Photos]["film.mp4"] = new("film", TaskCardTests.Now.UtcDateTime, 5L << 30);
        var (page, _, stored) = Open();
        _format = "FAT32";
        page.AddDriveCommand.Execute(null);

        page.Adding!.Folder.Path = Elements;
        await page.Adding.Looking;

        Assert.Contains("film.mp4", page.Adding.Folder.Error, StringComparison.Ordinal);
        Assert.False(page.Adding.AddCommand.CanExecute(null));
        Assert.Single(stored.Task.Links);
    }

    /// <summary>Two folders that are kept the same are two.</summary>
    [Fact]
    public void OnlyABackupGetsAnotherDrive()
    {
        var (page, _, _) = Open(purpose: TaskPurpose.Same);

        Assert.False(page.CanAddDrive);
        Assert.False(page.AddDriveCommand.CanExecute(null));
    }

    /// <summary>S3: it is asked first, and the files on both sides stay as they are.</summary>
    [Fact]
    public async Task RemovingATaskAsksAndLeavesTheFiles()
    {
        var (page, card, stored) = Open();
        await card.UpdateAsync();
        var (original, copy) = (Contents(Photos), Contents(Copy));

        page.RemoveCommand.Execute(null);
        Assert.True(page.IsAskingToRemove);
        Assert.Contains("stay as they are", page.RemoveQuestion, StringComparison.Ordinal);
        page.KeepCommand.Execute(null);
        Assert.False(page.IsAskingToRemove);
        Assert.Single(_store.GetTasks());

        page.RemoveCommand.Execute(null);
        await page.RemoveAsync();

        Assert.Empty(_store.GetTasks());
        Assert.Equal((original, copy), (Contents(Photos), Contents(Copy)));
        Assert.Empty(_home!.Cards);
        Assert.Null(_home.Page);
        Assert.NotNull(stored);
    }

    [Fact]
    public async Task ATaskThatCannotBeRemovedStays()
    {
        var (page, _, _) = Open();
        page.RemoveCommand.Execute(null);
        _store.BeforeWrite = () => throw new IOException("made up");

        await page.RemoveAsync();

        _store.BeforeWrite = null;
        Assert.Equal(Texts.NotSavedProblem.Text, page.Problem);
        Assert.Single(_store.GetTasks());
        Assert.Single(_home!.Cards);
        Assert.True(page.RunCommand.CanExecute(null));
    }

    /// <summary>I1: a card opens the page, and Back returns to Home.</summary>
    [Fact]
    public void BackReturnsToHome()
    {
        var (page, card, _) = Open();
        Assert.Same(page, _home!.Page);

        _home.BackCommand.Execute(null);

        Assert.Null(_home.Page);
        var told = false;
        page.PropertyChanged += (_, _) => told = true;
        card.ReadAgain();
        Assert.False(told); // it no longer listens
    }

    private string Contents(string folder) => string.Join("|", _folders[folder].OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => f.Key + f.Value?.Contents));

    private (TaskViewModel Page, TaskCard Card, StoredTask Stored) Open(StoredTask? stored = null, TaskPurpose purpose = TaskPurpose.Backup)
    {
        if (stored is null)
        {
            var start = _setup.Start(new TaskDraft("Photos", purpose, new(Photos), [new(Copy)]));
            stored = new StoredTask(
                _store, _places, _work, new FileMover().SetAside, _engine, _time, _scheduler, start.Task!.Id,
                checkpoints: Saved);
        }

        return TaskCardTests.WithoutContext(() =>
        {
            var card = new TaskCard(
                (progress, cancel, ended) => stored.Run(progress, cancel, ended), stored.Facts, stored.OriginalFolder, "", _time,
                setup: new(stored.Task.Name, stored.Task.Purpose, stored.Task.KeepDays));
            _home = new HomeViewModel(
                [card], _time, addTask: _ => { }, scheduler: _scheduler,
                pageOf: c => new TaskViewModel(c, stored, _setup, _home!.Remove, dialog =>
                {
                    _asked.Add(dialog);
                    (dialog.Name, dialog.OffSite) = ("Home drive", true);
                    return _namesDrive;
                }, _openedFolders.Add, _restored.Add, _previews.Add));
            _home.Open(card);
            return ((TaskViewModel)_home.Page!, card, stored);
        });
    }
}
