using BackSync.Core;
using BackSync.Core.Tests;

namespace BackSync.Presentation.Tests;

/// <summary>Home and the runs that nobody starts: "Pause everything" (SCR-HOME-01.E6, S5) and "Update everything" (R-RUN-002.C5).</summary>
public sealed class HomeAutomaticTests : IDisposable
{
    private readonly FakeTime _time = new(TaskCardTests.Now);
    private readonly MemoryStore _store = new();
    private readonly MemoryPlaces _files = new();
    private readonly FakePartitions _partitions = new();
    private readonly Notifier _notifier;
    private readonly List<Notification> _told = [];
    private Scheduler _scheduler;

    public HomeAutomaticTests()
    {
        _notifier = new Notifier(_time);
        _notifier.Due += (_, n) => _told.Add(n);
        _scheduler = Open();
    }

    public void Dispose()
    {
        _scheduler.Dispose();
        _store.Dispose();
    }

    [Fact]
    public async Task PauseEverythingHoldsUntilItIsClickedAgain()
    {
        using var home = Home();
        Assert.Equal((false, "Pause everything", null), (home.IsPaused, home.PauseText, home.PausedText));

        await home.PauseOrContinueAsync();

        Assert.True(_scheduler.IsPaused);
        Assert.Equal((true, "Continue", "Paused. Changes are not being copied."), (home.IsPaused, home.PauseText, home.PausedText));

        await home.PauseOrContinueAsync();

        Assert.False(_scheduler.IsPaused);
        Assert.Equal((false, "Pause everything", null), (home.IsPaused, home.PauseText, home.PausedText));
    }

    [Fact]
    public async Task APauseIsStillShownAfterARestart()
    {
        using (var home = Home())
        {
            await home.PauseOrContinueAsync();
        }

        Restart();
        using var again = Home();

        Assert.True(again.IsPaused);
        Assert.NotNull(again.PausedText);
    }

    /// <summary>UXR-GEN-004.C1: one reminder for each pause, and a click on it opens Home.</summary>
    [Fact]
    public async Task APauseOfADayIsToldOnce()
    {
        using var home = Home();
        _scheduler.Start(_ => Task.FromResult(true));
        await home.PauseOrContinueAsync();
        _time.Advance(TimeSpan.FromHours(23));
        Assert.Empty(_told);

        _time.Advance(TimeSpan.FromHours(1));
        var one = Assert.Single(_told);
        Assert.Equal(NotificationKind.Paused, one.Kind);
        Assert.Null(one.About);

        _time.Advance(TimeSpan.FromDays(3));
        Assert.Single(_told);
    }

    [Fact]
    public async Task APauseThatCannotBeSavedIsNotShown()
    {
        using var home = Home();
        _store.BeforeWrite = () => throw new IOException("made up");

        await home.PauseOrContinueAsync();

        Assert.False(home.IsPaused);
        Assert.Contains(Texts.NotSavedProblem.Text, home.Notice, StringComparison.Ordinal);
    }

    /// <summary>R-RUN-002.C5: nothing that is due by itself comes between the tasks of "Update everything".</summary>
    [Fact]
    public async Task UpdateEverythingGoesBeforeWhatIsDueByItself()
    {
        var link = Add();
        List<string> order = [];
        TaskCompletionSource first = new(), second = new(), automatic = new();
        using var home = Home(
            Card("One", () => { order.Add("one"); first.Task.Wait(); }),
            Card("Two", () => { order.Add("two"); second.Task.Wait(); }));
        _scheduler.Start(_ => { order.Add("automatic"); automatic.SetResult(); return Task.FromResult(true); });

        var all = home.UpdateAllAsync();
        _scheduler.Need(link);
        _time.Advance(TimeSpan.FromSeconds(30));
        first.SetResult();
        second.SetResult();
        await all;
        await automatic.Task;

        Assert.Equal(["one", "two", "automatic"], order);
    }

    [Fact]
    public void HomeWithoutASchedulerCannotPause()
    {
        using var home = TaskCardTests.WithoutContext(() => new HomeViewModel([], _time));

        Assert.False(home.PauseCommand.CanExecute(null));
    }

    private readonly string[] _pair = [@"C:\Mine", @"C:\Copy"];

    private Guid Add()
    {
        Place[] places = [.. _pair.Select(f =>
        {
            _files[f]["one.jpg"] = new("one", TaskCardTests.Now.UtcDateTime);
            return new Place(Guid.NewGuid(), f, PlaceKind.Computer, f, HasMarker: false);
        })];
        foreach (var place in places)
        {
            _store.SavePlace(place);
        }

        var link = new Link(Guid.NewGuid(), places[1].Id, 7, _time.GetUtcNow().UtcDateTime, Matched: true);
        _store.SaveTask(new SyncTask(
            Guid.NewGuid(), "Mine", TaskPurpose.Backup, TaskMode.Automatic, null, 30, [], false, places[0].Id, [link]));
        Restart();
        return link.Id;
    }

    private void Restart()
    {
        _scheduler.Dispose();
        _scheduler = Open();
    }

    private Scheduler Open()
    {
        var drives = new DriveRegistry(_store, _partitions, _files, _files, _time);
        var places = new PlaceRegistry(_store, _files, _files, new FakeLetters(), drives, _time);
        foreach (var place in _store.GetPlaces())
        {
            places.Look(place.Id);
        }

        return new Scheduler(_store, places, new DriveWork(drives, new FakeRemoval([]), _time), new FakePower(), _time);
    }

    private TaskCard Card(string name, Action run) => TaskCardTests.WithoutContext(() =>
    {
        var facts = new TaskCardTests.BackupFacts(_time, "/nas");
        TaskCardTests.OneRun one = (_, _) =>
        {
            run();
            return TaskCardTests.Clean;
        };
        return new TaskCard(
            facts.Record(one), look => [facts.Read(look)], "/laptop", "/nas", _time, setup: new CardSetup(name, TaskPurpose.Backup, 30));
    });

    private HomeViewModel Home(params TaskCard[] cards) =>
        TaskCardTests.WithoutContext(() => new HomeViewModel(cards, _time, notifier: _notifier, addTask: _ => { }, scheduler: _scheduler));
}
