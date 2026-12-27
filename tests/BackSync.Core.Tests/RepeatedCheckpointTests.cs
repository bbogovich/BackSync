namespace BackSync.Core.Tests;

/// <summary>The scheduler starts the checkpoints of a repeating task (R-CHK-002). The runs are only recorded.</summary>
public sealed class RepeatedCheckpointTests : IDisposable
{
    private const string Mine = @"C:\Mine";
    private const string OnUsb = @"E:\Points";
    private const long Large = 200L * 1024 * 1024;

    private static readonly Partition Usb = new(@"E:\", "BACKUP_A", "5A2C-91F4", "WD-1", "My Passport", "exFAT", 2_000);

    private readonly FakeTime _time = new(At("2027-01-31 09:00"));
    private readonly MemoryPlaces _files = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly FakePower _power = new();
    private readonly FakeFolders _folders;
    private readonly DriveRegistry _drives;
    private readonly PlaceRegistry _places;
    private readonly DriveWork _work;
    private readonly List<(Guid Link, DateTimeOffset At)> _started = [];
    private readonly HashSet<Guid> _long = [];
    private readonly Dictionary<Guid, TaskCompletionSource<bool>> _open = [];
    private Scheduler _scheduler;
    private RunOutcome _outcome = RunOutcome.Complete;
    private long _size = 1;

    public RepeatedCheckpointTests()
    {
        _folders = new FakeFolders(_files);
        _drives = new DriveRegistry(_store, _partitions, _folders, _files, _time);
        _places = new PlaceRegistry(_store, _folders, _files, new FakeNetwork(), _drives, _time);
        _work = new DriveWork(_drives, new FakeRemoval([]), _time);
        _partitions.Connected.Add(Usb);
        foreach (var folder in new[] { @"C:\", Mine, OnUsb, @"D:\", @"D:\Same" })
        {
            _ = _files[folder];
        }

        _scheduler = New();
    }

    public void Dispose()
    {
        _scheduler.Dispose();
        _folders.Dispose();
        _store.Dispose();
    }

    /// <summary>R-CHK-002.TC-1 (C2, C3), V1.</summary>
    [Fact]
    public void AMonthlyCheckpointIsSavedWhenAMonthHasPassedAndOnceAfterALongTimeAway()
    {
        var link = Add(RepeatEvery.Month);
        Saved(link);
        Begin();

        To("2027-02-28 08:59");
        Assert.Empty(_started);
        To("2027-02-28 09:01");
        Assert.Equal(link, Assert.Single(_started).Link);

        SetAway();
        To("2027-05-10 12:00");
        Assert.Single(_started);

        SetPresent();
        To("2027-05-10 12:01");
        Assert.Equal(2, _started.Count);
        Assert.InRange(_started[1].At - At("2027-05-10 12:00"), TimeSpan.Zero, TimeSpan.FromSeconds(10));

        // One, not one for each month; the next is counted from this one.
        To("2027-06-10 11:59");
        Assert.Equal(2, _started.Count);
        To("2027-06-10 12:01");
        Assert.Equal(3, _started.Count);
    }

    /// <summary>What ran out while the computer was off or asleep.</summary>
    [Fact]
    public void OneThatBecameDueWhileBackSyncWasOffIsSavedAfterTheStart()
    {
        var link = Add(RepeatEvery.Week);
        Saved(link);
        _time.Set(At("2027-04-01 10:00"));
        Begin();
        To("2027-04-01 10:01");
        Assert.Single(_started);
        To("2027-04-08 09:00");
        Assert.Single(_started);
    }

    /// <summary>A sleep makes the timers late, and the clock can be moved: it is looked at once an hour at least.</summary>
    [Fact]
    public void AClockThatIsMovedIsNoticedWithinAnHour()
    {
        Saved(Add(RepeatEvery.Quarter));
        Begin();
        _time.Set(At("2027-05-02 09:00"));
        To("2027-05-02 10:01");
        Assert.Single(_started);
    }

    [Fact]
    public void AClockThatIsSetBackByYearsSavesOneMoreAndThenGoesOn()
    {
        _time.Set(At("2035-01-01 09:00"));
        var link = Add(RepeatEvery.Month);
        Saved(link);
        _time.Set(At("2027-01-31 09:00"));
        Begin();
        To("2027-01-31 12:00");
        Assert.Single(_started);
        To("2027-02-28 08:00");
        Assert.Single(_started);
        To("2027-02-28 12:00");
        Assert.Equal(2, _started.Count);
    }

    [Fact]
    public void OneThatIsSavedOnRequestIsNeverStarted()
    {
        Saved(Add(null));
        Begin();
        To("2028-01-31 09:00");
        Assert.Empty(_started);
    }

    /// <summary>R-CHK-002.TC-1 (C4).</summary>
    [Fact]
    public void ItFollowsTheRunsThatInvolveItsOriginal()
    {
        var checkpoint = Add(RepeatEvery.Month);
        var backup = Add(null, TaskPurpose.Backup, @"D:\Backup");
        var same = Add(null, TaskPurpose.Same, @"D:\Same");
        Saved(checkpoint);
        _long.UnionWith([backup, same]);
        Begin();
        To("2027-02-28 08:59");

        _scheduler.Need(backup);
        _scheduler.Need(same);
        To("2027-02-28 09:30");
        Assert.Equal([same], _started.Select(s => s.Link));
        End(same);
        To("2027-02-28 09:31");
        Assert.Equal([same, backup], _started.Select(s => s.Link));
        End(backup);
        To("2027-02-28 09:32");
        Assert.Equal([same, backup, checkpoint], _started.Select(s => s.Link));
    }

    /// <summary>Several places that come back together: the order holds as well (R-RUN-002.C2).</summary>
    [Fact]
    public void WhenItsDriveComesBackTheOthersStillGoFirst()
    {
        var checkpoint = Add(RepeatEvery.Month);
        var backup = Add(null, TaskPurpose.Backup, @"E:\Backup");
        Saved(checkpoint);
        Begin();
        SetAway();
        To("2027-03-05 09:00");
        Assert.Empty(_started);

        SetPresent();
        _scheduler.Need(backup);
        To("2027-03-05 09:01");
        Assert.Equal([backup, checkpoint], _started.Select(s => s.Link));
    }

    /// <summary>R-RUN-002.C6.</summary>
    [Fact]
    public void APauseHoldsItAndNothingIsLost()
    {
        var link = Add(RepeatEvery.Month);
        Saved(link);
        Begin();
        _scheduler.Pause();
        To("2027-03-05 09:00");
        Assert.Empty(_started);
        _scheduler.Continue();
        To("2027-03-05 09:01");
        Assert.Single(_started);

        Change(link, t => t with { Paused = true });
        To("2027-06-05 09:00");
        Assert.Single(_started);
        Change(link, t => t with { Paused = false });
        To("2027-06-05 09:01");
        Assert.Equal(2, _started.Count);
    }

    /// <summary>A longer time or "Only when I ask" counts at once, also for one that waits already.</summary>
    [Fact]
    public void AnotherTimeToRepeatCountsAtOnce()
    {
        var link = Add(RepeatEvery.Week);
        Saved(link);
        Begin();
        SetAway();
        To("2027-02-20 09:00");
        Change(link, t => t with { Repeat = RepeatEvery.Month });
        SetPresent();
        To("2027-02-20 10:00");
        Assert.Empty(_started);

        Change(link, t => t with { Repeat = RepeatEvery.Week });
        To("2027-02-20 10:01");
        Assert.Single(_started);

        SetAway();
        To("2027-04-20 09:00");
        Change(link, t => t with { Mode = TaskMode.OnRequest, Repeat = null });
        SetPresent();
        To("2027-04-30 10:00");
        Assert.Single(_started);
    }

    /// <summary>R-CHK-002.C5: a day after one that failed, also over a restart.</summary>
    [Fact]
    public void OneThatFailsIsTriedAgainOnceADay()
    {
        var link = Add(RepeatEvery.Month);
        Saved(link);
        _outcome = RunOutcome.Failed;
        Begin();
        To("2027-02-28 12:00");
        Assert.Single(_started);
        _scheduler.Dispose();
        _scheduler = New();
        Begin();
        To("2027-03-01 08:59");
        Assert.Single(_started);
        To("2027-03-10 08:00");
        Assert.Equal(10, _started.Count);

        _outcome = RunOutcome.CompleteWithSkips;
        To("2027-03-20 09:00");
        Assert.Equal(11, _started.Count); // files that it lacks are no reason for another
    }

    /// <summary>R-CHK-002.C5: a drive that comes and goes does not start a full copy each time.</summary>
    [Fact]
    public void OneThatWasCutOffIsStartedAgainAfterAnHourWhenItsDriveIsThere()
    {
        Saved(Add(RepeatEvery.Month));
        _outcome = RunOutcome.Stopped;
        Begin();
        To("2027-02-28 09:01");
        Assert.Single(_started);
        for (var i = 10; i < 50; i += 10)
        {
            SetAway();
            To($"2027-02-28 09:{i}");
            SetPresent();
        }

        To("2027-02-28 09:59");
        Assert.Single(_started);
        _outcome = RunOutcome.Complete;
        To("2027-02-28 10:01");
        Assert.Equal(2, _started.Count);
    }

    /// <summary>Nothing is recorded when the store itself fails; that must not make a loop.</summary>
    [Fact]
    public void ARunThatLeavesNoTraceIsNotRepeatedAtOnce()
    {
        Saved(Add(RepeatEvery.Month));
        _outcome = RunOutcome.NotStarted;
        Begin();
        To("2027-02-28 09:59");
        Assert.Single(_started);
        To("2027-02-28 10:01");
        Assert.Equal(2, _started.Count);
    }

    /// <summary>R-CHK-002.C6.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnALowBatteryOneWithLargeFilesWaitsForPower(bool byTheSetting)
    {
        Saved(Add(RepeatEvery.Month));
        _size = Large;
        _power.Now = new PowerNow(false, 15);
        Begin();
        To("2027-03-01 09:00");
        Assert.Single(_started); // it looked once, and does not read everything again and again
        Assert.Null(_store.Runs.Find(r => r.StartedUtc > Now.AddDays(-2)));

        if (byTheSetting)
        {
            _scheduler.Change(s => s with { IsEasyOnBattery = false });
        }
        else
        {
            _power.Now = new PowerNow(true);
        }

        To("2027-03-01 09:01");
        Assert.Equal(2, _started.Count);
        Assert.Equal(RunOutcome.Complete, _store.Runs[^1].Outcome);
        To("2027-03-20 09:00");
        Assert.Equal(2, _started.Count);
    }

    [Fact]
    public void ASmallOneDoesNotWaitForPower()
    {
        Saved(Add(RepeatEvery.Month));
        _power.Now = new PowerNow(false, 15);
        Begin();
        To("2027-02-28 09:01");
        Assert.Equal(RunOutcome.Complete, _store.Runs[^1].Outcome);
        Assert.Single(_started);
    }

    /// <summary>One that the user asks for counts, so none follows it at once.</summary>
    [Fact]
    public void OneThatTheUserAsksForTakesThePlaceOfTheOneThatIsDue()
    {
        var link = Add(RepeatEvery.Month);
        Saved(link);
        Begin();
        SetAway();
        To("2027-03-05 09:00");
        SetPresent();
        using (var request = _scheduler.Ask(TaskOf(link).Id, [link]))
        using (request.Take(link, CancellationToken.None))
        {
            Assert.Empty(_started);
            To("2027-03-05 11:00");
            Assert.Empty(_started);
            Saved(link);
        }

        To("2027-04-05 09:00");
        Assert.Empty(_started);
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    private static DateTimeOffset At(string text) =>
        DateTimeOffset.Parse(text + "Z", System.Globalization.CultureInfo.InvariantCulture);

    private void To(string time) => _time.Advance(At(time) - _time.GetUtcNow());

    private Scheduler New()
    {
        var scheduler = new Scheduler(_store, _places, _work, _power, _time);
        scheduler.Failed += e => throw new InvalidOperationException("The scheduler failed.", e);
        return scheduler;
    }

    private void Begin()
    {
        LookForPlaces();
        _scheduler.Start(Run);
    }

    /// <summary>As a run does: it records what became of it, and one that is put off leaves no trace.</summary>
    private Task<bool> Run(Turn turn)
    {
        _started.Add((turn.LinkId, _time.GetUtcNow()));
        if (_long.Contains(turn.LinkId))
        {
            return (_open[turn.LinkId] = new()).Task;
        }

        if (!turn.PutsOff(_size) && _outcome != RunOutcome.NotStarted)
        {
            Saved(turn.LinkId, _outcome);
        }

        return Task.FromResult(true);
    }

    private void End(Guid link)
    {
        var context = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null); // so that what waits goes on in this thread
        _open[link].SetResult(true);
        SynchronizationContext.SetSynchronizationContext(context);
    }

    private void Saved(Guid link, RunOutcome outcome = RunOutcome.Complete)
    {
        var id = Guid.NewGuid();
        _store.StartRun(id, link, Now);
        _store.FinishRun(id, Now, new RunResult(outcome, 1, 0, []));
    }

    private SyncTask TaskOf(Guid link) => _store.GetTasks().Single(t => t.Links.Any(l => l.Id == link));

    private void Change(Guid link, Func<SyncTask, SyncTask> change)
    {
        _store.SaveTask(change(TaskOf(link)));
        _scheduler.Look();
    }

    private Guid Add(RepeatEvery? repeat, TaskPurpose purpose = TaskPurpose.Checkpoint, string destination = OnUsb)
    {
        _ = _files[destination];
        var link = new Link(Guid.NewGuid(), Place(destination, PlaceSide.Destination), 7, Now);
        var mode = purpose == TaskPurpose.Checkpoint && repeat is null ? TaskMode.OnRequest : TaskMode.Automatic;
        _store.SaveTask(new SyncTask(
            Guid.NewGuid(), "Task", purpose, mode, repeat, 30, [], false, Place(Mine, PlaceSide.Source), [link]));
        return link.Id;

        Guid Place(string folder, PlaceSide side)
        {
            var choice = _places.Choose(folder, purpose, side);
            Assert.Null(choice.Refusal);
            return choice.Place!.Id;
        }
    }

    private void SetAway()
    {
        _partitions.Connected.Clear();
        LookForPlaces();
    }

    private void SetPresent()
    {
        _partitions.Connected.Add(Usb);
        LookForPlaces();
    }

    private void LookForPlaces()
    {
        _drives.Look();
        foreach (var place in _store.GetPlaces())
        {
            _places.Look(place.Id);
        }
    }
}
