using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>SCR-SET-01.E4: the switch for the battery (R-RUN-001.C6).</summary>
public sealed class SettingsViewModelTests : IDisposable
{
    private readonly MemoryStore _store = new();
    private readonly Scheduler _scheduler;

    public SettingsViewModelTests()
    {
        var (time, files) = (new FakeTime(TaskCardTests.Now), new MemoryPlaces());
        var drives = new DriveRegistry(_store, new FakePartitions(), files, files, time);
        _scheduler = new Scheduler(
            _store, new PlaceRegistry(_store, files, files, new FakeLetters(), drives, time),
            new DriveWork(drives, new FakeRemoval([]), time), new FakePower(), time);
    }

    public void Dispose()
    {
        _scheduler.Dispose();
        _store.Dispose();
    }

    [Fact]
    public async Task ItIsOnToBeginWithAndAChangeAppliesAtOnce()
    {
        var model = new SettingsViewModel(_scheduler);
        Assert.True(model.IsEasyOnBattery);

        model.IsEasyOnBattery = false;
        await model.Saving;

        Assert.Equal((false, null), (model.IsEasyOnBattery, model.Problem));
        Assert.False(_store.GetSettings().IsEasyOnBattery);
        Assert.False(new SettingsViewModel(_scheduler).IsEasyOnBattery);
    }

    [Fact]
    public async Task AChangeThatCannotBeSavedIsTakenBack()
    {
        var model = new SettingsViewModel(_scheduler);
        _store.BeforeWrite = () => throw new IOException("made up");

        model.IsEasyOnBattery = false;
        await model.Saving;

        Assert.Equal((true, Texts.NotSavedProblem.Text), (model.IsEasyOnBattery, model.Problem));
    }
}
