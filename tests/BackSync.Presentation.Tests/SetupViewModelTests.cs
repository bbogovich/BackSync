using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>R-UI-001: the steps of the setup, on folders, drives and a NAS that exist only in memory.</summary>
public sealed class SetupViewModelTests : IDisposable
{
    private const string Photos = @"C:\Photos";
    private const string Nas = @"\\nas\documents\Album";
    private const string Drive = @"E:\";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private readonly MemoryPlaces _folders = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly List<(SyncTask Task, MatchAnswer? Answer)> _started = [];
    private readonly List<DriveDialogViewModel> _asked = [];
    private readonly TaskSetup _setup;
    private DriveRoom? _room;
    private string? _format;
    private Func<DriveDialogViewModel, bool> _nameDrive;

    public SetupViewModelTests()
    {
        _nameDrive = dialog =>
        {
            (dialog.Name, dialog.OffSite) = ("Home drive", true);
            return true;
        };
        _partitions.Connected.Add(new Partition(Drive, "Elements", "P1", "H1", null, "NTFS", 4));
        foreach (var folder in new[] { Photos, @"\\nas\documents", Nas, Drive })
        {
            _ = _folders[folder];
        }

        _folders[Photos]["one.jpg"] = new("one", Noon);
        var time = new FakeTime(Noon);
        var drives = new DriveRegistry(_store, _partitions, _folders, _folders, time);
        _setup = new TaskSetup(
            _store, new PlaceRegistry(_store, _folders, _folders, new FakeLetters(), drives, time), drives,
            new DriveWork(drives, new FakeRemoval([]), time), _folders,
            new SyncEngine(_folders, _folders, new FakeRoom(() => _room, _ => _format), time), time);
    }

    public void Dispose() => _store.Dispose();

    /// <summary>TC-1 (C1, C3): a backup to two places, from the first step to the task.</summary>
    /// <summary>SCR-SET-01.E2: the setup suggests what the settings say.</summary>
    [Fact]
    public void TheDaysOfTheSettingsAreSuggested()
    {
        _store.ChangeSettings(s => s with { KeepDays = 90 });
        Assert.Equal(90, Model().KeepDays.Chosen!.Value);
    }

    [Fact]
    public async Task ABackupIsSetUpInFourSteps()
    {
        using var model = Model();
        Assert.Equal((SetupStep.Purpose, "Step 1 of 4", false, false), (model.Step, model.StepText, CanGoOn(model), model.BackCommand.CanExecute(null)));

        model.Purposes.Choose(TaskPurpose.Backup);
        await model.NextAsync();
        Assert.Equal((SetupStep.Folders, "Step 2 of 4 · Keep a backup up to date", false), (model.Step, model.StepText, CanGoOn(model)));

        await Choose(model.First, Photos, model);
        Assert.Equal("Photos", model.Name);
        await Choose(model.Destinations[0], Nas, model);
        model.AddDriveCommand.Execute(null);
        Assert.False(CanGoOn(model));
        await Choose(model.Destinations[1], Drive, model);
        Assert.Equal(@"E:\Photos", model.Destinations[1].Path); // never the whole drive

        await model.NextAsync();
        Assert.Equal((SetupStep.Times, "Step 3 of 4 · Keep a backup up to date"), (model.Step, model.StepText));
        Assert.Equal([7, 45], model.Destinations.Select(d => d.Reminders.Chosen!.Value));
        Assert.Equal((new TaskTime(TaskMode.Automatic), 30), (model.Modes.Chosen!.Value, model.KeepDays.Chosen!.Value));

        await model.NextAsync();
        Assert.Equal((SetupStep.Summary, "Step 4 of 4 · Keep a backup up to date", "Start"), (model.Step, model.StepText, model.NextText));
        Assert.StartsWith(
            "Whenever something changes in “Photos”, BackSync copies it to “Album” on NAS and “Photos” on Home drive.", model.WillDo, StringComparison.Ordinal);
        Assert.Contains("30 days", model.Deleted, StringComparison.Ordinal);
        Assert.Equal("BackSync will never change or delete anything in “Photos”.", model.Never);
        Assert.StartsWith("First run: 1 file, ", model.FirstRun, StringComparison.Ordinal);
        AssertNothingWritten();

        await model.NextAsync();
        var (task, answer) = Assert.Single(_started);
        Assert.Equal(("Photos", TaskPurpose.Backup, 2, null), (task.Name, task.Purpose, task.Links.Count, answer));
        Assert.Equal(("Home drive", true), (_store.GetDrives().Single().Name, _store.GetDrives().Single().OffSite));
        Assert.True(model.IsDone);
    }

    /// <summary>TC-1 (C2, C3): only two filled folders are compared, and the choice goes with the task.</summary>
    [Fact]
    public async Task TwoFilledFoldersAreCompared()
    {
        _folders[Nas]["one.jpg"] = new("other", Noon.AddDays(-1));
        using var model = await AtFolders(TaskPurpose.Same, Nas);

        await model.NextAsync();
        Assert.Equal((SetupStep.Match, "Step 3 of 4 · Keep two folders the same", false), (model.Step, model.StepText, CanGoOn(model)));
        Assert.Equal(("“Photos”", "“Album” on NAS"), (model.Match!.FirstName, model.Match.SecondName));

        model.Match.Choices.Choose(MatchChoice.OneByOne);
        await model.NextAsync();
        Assert.Equal(SetupStep.Times, model.Step);
        await model.NextAsync();
        Assert.StartsWith("Whenever something changes in “Photos” or in “Album” on NAS, BackSync does the same", model.WillDo, StringComparison.Ordinal);
        Assert.Contains("Let me decide one by one", model.WillDo, StringComparison.Ordinal);
        Assert.Contains("one folder", model.Deleted, StringComparison.Ordinal);
        Assert.StartsWith("BackSync will never", model.Never, StringComparison.Ordinal);

        await model.NextAsync();
        Assert.Equal(MatchChoice.OneByOne, Assert.Single(_started).Answer?.Choice);
    }

    [Fact]
    public async Task OneFilledFolderIsNotCompared()
    {
        using var model = await AtFolders(TaskPurpose.Same, Nas);
        Assert.False(model.AddDriveCommand.CanExecute(null));

        await model.NextAsync();
        Assert.Equal((SetupStep.Times, null), (model.Step, model.Match));

        model.BackCommand.Execute(null);
        Assert.Equal(SetupStep.Folders, model.Step);
        model.BackCommand.Execute(null);
        Assert.Equal((SetupStep.Purpose, TaskPurpose.Same), (model.Step, model.Purposes.Chosen!.Value));
    }

    /// <summary>TC-1 (C5): the three questions reach each purpose; those who want earlier dates get a checkpoint.</summary>
    [Theory]
    [InlineData(TaskPurpose.Same, true)]
    [InlineData(TaskPurpose.Backup, false, false, true)]
    [InlineData(TaskPurpose.Checkpoint, false, true)]
    [InlineData(TaskPurpose.Checkpoint, false, false, false)]
    public void ThreeQuestionsLeadToAPurpose(TaskPurpose purpose, params bool[] answers)
    {
        using var model = Model();
        model.HelpCommand.Execute(null);
        string[] questions = [Texts.SetupHelpBoth, Texts.SetupHelpDate, Texts.SetupHelpFollow];

        foreach (var (question, answer) in questions.Zip(answers))
        {
            Assert.Equal(question, model.Question);
            (answer ? model.AnswerYesCommand : model.AnswerNoCommand).Execute(null);
        }

        Assert.Null(model.Question);
        Assert.Equal(purpose, model.Purposes.Chosen?.Value);
    }

    /// <summary>
    /// R-CHK-001.TC-2 (C3), DLG-SETUP-03.S1, DLG-SETUP-05.S1: before "Start" the user is told what each checkpoint needs. There is
    /// nobody to remind and nothing to keep.
    /// </summary>
    [Fact]
    public async Task TheSetupOfACheckpointSaysWhatEachNeeds()
    {
        _folders[Photos]["one.jpg"] = new(new string('x', 2048), Noon);
        using var model = await AtFolders(TaskPurpose.Checkpoint, Nas);
        Assert.Equal((Texts.SetupFromBackup, Texts.SetupToCheckpoints), (model.First.Label, model.Destinations[0].Label));

        await model.NextAsync();
        Assert.Equal((SetupStep.Times, "Step 3 of 4 · Save a checkpoint", false), (model.Step, model.StepText, model.HasReminders));
        Assert.Equal(["Only when I ask", "Every week", "Every month", "Every 3 months"], model.Modes.Items.Select(m => m.Text));
        Assert.Equal(new TaskTime(TaskMode.OnRequest), model.Modes.Chosen!.Value); // nothing fills a drive unless it was chosen

        await model.NextAsync();
        Assert.Empty(_started);
        Assert.True(CanGoOn(model));
        Assert.Contains("Save one now", model.WillDo, StringComparison.Ordinal);
        Assert.Contains("stay in the checkpoints", model.Deleted, StringComparison.Ordinal);
        Assert.Contains("never change a checkpoint", model.Never, StringComparison.Ordinal);
        Assert.Contains("Each checkpoint needs the full 2 KB", model.FirstRun, StringComparison.Ordinal);

        await model.NextAsync();
        Assert.Equal((TaskPurpose.Checkpoint, TaskMode.OnRequest), (Assert.Single(_started).Task.Purpose, _started[0].Task.Mode));
        Assert.Null(_started[0].Task.Repeat);
    }

    /// <summary>R-CHK-002.C2, DLG-SETUP-03.S1, DLG-SETUP-05.S1: the summary says how often a full copy is saved.</summary>
    [Theory]
    [InlineData(RepeatEvery.Week, "a week")]
    [InlineData(RepeatEvery.Month, "a month")]
    [InlineData(RepeatEvery.Quarter, "three months")]
    public async Task ACheckpointCanBeRepeated(RepeatEvery repeat, string said)
    {
        using var model = await AtFolders(TaskPurpose.Checkpoint, Nas);
        await model.NextAsync();
        model.Modes.Choose(new(TaskMode.Automatic, repeat));

        await model.NextAsync();
        Assert.Contains($"when {said} ", model.WillDo, StringComparison.Ordinal);
        Assert.Contains("full copy", model.WillDo, StringComparison.Ordinal);
        Assert.Contains("is connected again", model.WillDo, StringComparison.Ordinal);
        Assert.DoesNotContain("up to date", model.WillDo, StringComparison.Ordinal);
        Assert.Contains("stay in the checkpoints", model.Deleted, StringComparison.Ordinal);

        await model.NextAsync();
        Assert.Equal((TaskMode.Automatic, (RepeatEvery?)repeat), (Assert.Single(_started).Task.Mode, _started[0].Task.Repeat));
    }

    /// <summary>What was chosen for a checkpoint is not left behind when the user takes another purpose.</summary>
    [Fact]
    public async Task AnotherPurposeHasItsOwnTimes()
    {
        using var model = await AtFolders(TaskPurpose.Checkpoint, Nas);
        model.Modes.Choose(new(TaskMode.Automatic, RepeatEvery.Week));
        model.Purposes.Choose(TaskPurpose.Backup);

        Assert.True(model.HasReminders);
        Assert.Equal(new TaskTime(TaskMode.Automatic), model.Modes.Chosen!.Value);
        Assert.Equal(2, model.Modes.Items.Count);
        Assert.Equal(Texts.SetupToBackup, model.Destinations[0].Label);
    }

    /// <summary>TC-2 (C4): Next is off, and the missing amount is shown.</summary>
    [Fact]
    public async Task AFolderThatDoesNotFitStopsTheSetup()
    {
        _folders[Photos]["one.jpg"] = new(new string('x', 4096), Noon);
        _room = new DriveRoom(1024, 4096);
        using var model = await AtFolders(TaskPurpose.Backup, Nas);

        Assert.False(CanGoOn(model));
        Assert.Contains("NAS has 1 KB free", model.Destinations[0].Error, StringComparison.Ordinal);
        Assert.Contains("are missing", model.Destinations[0].Error, StringComparison.Ordinal);

        _room = null;
        await model.CheckAgainAsync();
        Assert.True(CanGoOn(model));
        Assert.Null(model.Destinations[0].Error);
    }

    /// <summary>TC-2 (C6): closing the dialog at any step leaves nothing.</summary>
    [Fact]
    public async Task CancelLeavesNothing()
    {
        _folders[Nas]["one.jpg"] = new("other", Noon.AddDays(-1));
        for (var steps = 0; steps < 4; steps++)
        {
            using var model = await AtFolders(TaskPurpose.Same, Nas);
            for (var step = 0; step < steps; step++)
            {
                model.Match?.Choices.Choose(MatchChoice.Newer);
                await model.NextAsync();
            }
        }

        AssertNothingWritten();
        Assert.Empty(_started);
    }

    /// <summary>TC-2 (C7): a typed network path is taken, and its computer is offered by name afterwards.</summary>
    [Fact]
    public async Task ATypedNetworkPathIsTaken()
    {
        using (var model = await AtFolders(TaskPurpose.Backup, @"\\nas\documents"))
        {
            Assert.Equal((@"\\nas\documents\Photos", null), (model.Destinations[0].Path, model.Destinations[0].Error));
            await model.NextAsync();
            await model.NextAsync();
            await model.NextAsync();
            Assert.Single(_started);
        }

        using var next = Model();
        await next.OffersRead;
        Assert.Equal("NAS", next.Offers[0].Name);
    }

    [Theory]
    [InlineData(@"\\nas\nothing", "cannot open “\\\\nas\\nothing”")]
    [InlineData(@"C:\Photos", "already one of the folders")]
    [InlineData(@"nonsense", "cannot open")]
    public async Task AFolderThatCannotWorkIsRefusedWithTheReason(string folder, string reason)
    {
        using var model = await AtFolders(TaskPurpose.Backup, folder);

        Assert.Contains(reason, model.Destinations[0].Error, StringComparison.Ordinal);
        Assert.False(CanGoOn(model));
    }

    /// <summary>DLG-SETUP-02.S2: the other task is named.</summary>
    [Fact]
    public async Task TheOtherTaskThatIsInTheWayIsNamed()
    {
        _ = _folders[@"C:\Plans"];
        Assert.NotNull(_setup.Start(new("Plans", TaskPurpose.Backup, new(@"C:\Plans"), [new(Nas)])).Task);

        using var model = await AtFolders(TaskPurpose.Backup, Nas);

        Assert.Contains("“Plans”", model.Destinations[0].Error, StringComparison.Ordinal);
    }

    /// <summary>DLG-SETUP-02.S3 (R-CPY-003.C2): the largest file is named.</summary>
    [Fact]
    public async Task AFileTooLargeForTheDriveIsNamed()
    {
        _format = "FAT32";
        _folders[Photos]["one.jpg"] = new("film", Noon, 5L << 30);
        using var model = await AtFolders(TaskPurpose.Backup, Nas);

        Assert.Contains("“one.jpg”, which has 5 GB", model.Destinations[0].Error, StringComparison.Ordinal);
        Assert.False(CanGoOn(model));
    }

    /// <summary>DLG-SETUP-02.I2: a drive without a name cannot be used, and it is asked for once.</summary>
    [Fact]
    public async Task ANewDriveIsNamedFirst()
    {
        var named = _nameDrive;
        _nameDrive = _ => false;
        using var model = await AtFolders(TaskPurpose.Backup, @"E:\Copies");
        Assert.False(CanGoOn(model));

        _ = _folders[@"E:\Copies"];
        await model.CheckAgainAsync();
        Assert.Equal((false, true), (CanGoOn(model), model.Destinations[0].NeedsName));

        _nameDrive = named;
        await model.NameDriveAsync(model.Destinations[0]);
        Assert.True(CanGoOn(model));
        Assert.Equal("On Home drive", model.Destinations[0].PlaceText);

        var asked = _asked.Count;
        await Choose(model.Destinations[0], Drive, model);
        Assert.Equal(asked, _asked.Count);
        Assert.True(CanGoOn(model));
        Assert.Empty(_store.GetDrives());
    }

    /// <summary>A start that is refused goes back to the folder with the reason, and nothing is left.</summary>
    [Fact]
    public async Task ARefusedStartGoesBackToTheFolders()
    {
        using var model = await AtFolders(TaskPurpose.Backup, Nas);
        await model.NextAsync();
        await model.NextAsync();
        _ = _folders[@"C:\Plans"];
        Assert.NotNull(_setup.Start(new("Plans", TaskPurpose.Backup, new(@"C:\Plans"), [new(Nas)])).Task);

        await model.NextAsync();

        Assert.Empty(_started);
        Assert.Equal((SetupStep.Folders, false), (model.Step, model.IsDone));
        Assert.Contains("“Plans”", model.Destinations[0].Error, StringComparison.Ordinal);
        Assert.False(CanGoOn(model));
        Assert.Single(_store.GetTasks());
    }

    /// <summary>What is kept nowhere is never promised, and the choice carries a warning.</summary>
    [Fact]
    public async Task KeepingNothingIsWarnedAbout()
    {
        using var model = await AtFolders(TaskPurpose.Backup, Nas);
        await model.NextAsync();
        Assert.Null(model.KeepWarning);

        model.KeepDays.Choose(0);
        model.Modes.Choose(new(TaskMode.OnRequest));
        Assert.Equal(Texts.SetupKeepWarning, model.KeepWarning);
        await model.NextAsync();

        Assert.DoesNotContain("days", model.Deleted, StringComparison.Ordinal);
        Assert.StartsWith("When you click Update now", model.WillDo, StringComparison.Ordinal);
        await model.NextAsync();
        Assert.Equal((0, TaskMode.OnRequest), (_started[0].Task.KeepDays, _started[0].Task.Mode));
    }

    /// <summary>Going back to the purpose keeps the folders, also the one that BackSync will make on a drive.</summary>
    [Fact]
    public async Task AnotherPurposeKeepsTheFolders()
    {
        using var model = await AtFolders(TaskPurpose.Backup, Drive);
        model.BackCommand.Execute(null);
        model.Purposes.Choose(TaskPurpose.Same);
        await model.Looking;
        await model.NextAsync();

        Assert.Equal((Photos, @"E:\Photos", null), (model.First.Path, model.Destinations[0].Path, model.Destinations[0].Error));
        Assert.True(CanGoOn(model));
        Assert.False(model.AddDriveCommand.CanExecute(null));
    }

    private static bool CanGoOn(SetupViewModel model) => model.NextCommand.CanExecute(null);

    private static async Task Choose(SetupFolder folder, string path, SetupViewModel model)
    {
        await model.Looking; // the app has one thread for this; here the look before could still be ending on another
        folder.Path = path;
        await model.Looking;
    }

    private SetupViewModel Model(TaskPurpose? purpose = null) => TaskCardTests.WithoutContext(() => new SetupViewModel(
        _setup, (task, answer) => _started.Add((task, answer)), purpose, dialog =>
        {
            _asked.Add(dialog);
            return _nameDrive(dialog);
        }));

    private async Task<SetupViewModel> AtFolders(TaskPurpose purpose, string second)
    {
        var model = Model(purpose); // as when it was chosen on Home already
        Assert.Equal(SetupStep.Folders, model.Step);
        await Choose(model.First, Photos, model);
        await Choose(model.Destinations[0], second, model);
        return model;
    }

    private void AssertNothingWritten()
    {
        Assert.Empty(_folders.Markers);
        Assert.Empty(_store.GetPlaces());
        Assert.Empty(_store.GetTasks());
        Assert.Empty(_store.GetDrives());
    }
}
