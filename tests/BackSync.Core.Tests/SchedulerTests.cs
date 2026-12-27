namespace BackSync.Core.Tests;

/// <summary>R-RUN-002: which link runs when, with the real finder, places and runs, and a made-up clock and power.</summary>
public sealed partial class SchedulerTests : IDisposable
{
    private const string Mine = @"C:\Mine";
    private const string Other = @"C:\Other";
    private const string OnUsb = @"E:\Photos";
    private const string OnUsbToo = @"E:\Films";
    private const string OnSecond = @"F:\Copy";
    private const string Share = @"\\nas\home";
    private const long Large = 200L * 1024 * 1024;

    private static readonly DateTimeOffset Noon = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly Partition Usb = new(@"E:\", "BACKUP_A", "5A2C-91F4", "WD-1", "My Passport", "exFAT", 2_000);
    private static readonly Partition Second = new(@"F:\", "BACKUP_B", "77AB-0C31", "WD-2", "Elements", "exFAT", 3_000);

    private readonly FakeTime _time = new(Noon);
    private readonly MemoryPlaces _files = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly FakePower _power = new();
    private readonly FakeFolders _folders;
    private readonly FakeRemoval _removal = new([]);
    private readonly DriveRegistry _drives;
    private readonly PlaceRegistry _places;
    private readonly DriveWork _work;
    private readonly FakeFolderNotices _notices = new();
    private readonly SyncEngine _engine;
    private ChangeFinder _finder;
    private readonly List<ChangeFinder> _finders = [];
    private readonly List<Scheduler> _schedulers = [];
    private Scheduler _scheduler;

    // The automatic runs, and when each began.
    private readonly List<(Guid Link, TimeSpan At)> _started = [];
    private readonly List<DestinationRun> _ended = [];
    private readonly List<TimeSpan> _reminders = []; // that everything is paused

    // Runs that go on until the test ends them.
    private readonly Dictionary<Guid, TaskCompletionSource<bool>> _open = [];
    private readonly HashSet<Guid> _long = [];
    private bool _mayFail;

    public SchedulerTests()
    {
        _folders = new FakeFolders(_files);
        _drives = new DriveRegistry(_store, _partitions, _folders, _files, _time);
        _places = new PlaceRegistry(_store, _folders, _files, new FakeNetwork(), _drives, _time);
        _work = new DriveWork(_drives, _removal, _time);
        _engine = new SyncEngine(_files, _files, new FakeRoom(), _time);
        _partitions.Connected.AddRange([Usb, Second]);
        foreach (var folder in new[] { @"C:\", @"D:\", Mine, Other, OnUsb, OnUsbToo, OnSecond, Share })
        {
            _ = _files[folder];
        }

        (_finder, _scheduler) = Open();
        _engine.Scanned += _finder.Scanned;
    }

    public void Dispose()
    {
        _schedulers.ForEach(s => s.Dispose());
        _finders.ForEach(f => f.Dispose());
        _folders.Dispose();
        _store.Dispose();
    }

    /// <summary>R-RUN-002.TC-1 (C1, C2, C4), V1.</summary>
    [Fact]
    public void WhatWaitedForItsPlacesRunsInOrderWhenTheyArrive()
    {
        var later = Add(TaskPurpose.Backup, Mine, @"E:\Later", TaskMode.OnRequest);
        var checkpoint = Add(TaskPurpose.Checkpoint, Mine, @"E:\Points");
        var backup = Add(TaskPurpose.Backup, Mine, OnUsb);
        var same = Add(TaskPurpose.Same, Mine, Share);
        _long.Add(checkpoint); // only its place in the order counts
        Begin();
        _scheduler.Need(checkpoint); // no changed file makes it due, its time does (R-CHK-002)
        Advance(5);
        End(checkpoint);
        SetAway();
        _started.Clear();
        _files[Mine]["report.txt"] = new("written on the trip", Now);
        Advance(3600);
        Assert.Empty(_started);

        _files[Share]["plan.txt"] = new("from the NAS", Now);
        var arrived = Elapsed;
        SetPresent();
        _scheduler.Need(checkpoint);
        Advance(10);

        Assert.Equal([same, backup, checkpoint], _started.Select(s => s.Link));
        Assert.All(_started, s => Assert.InRange(s.At - arrived, TimeSpan.Zero, TimeSpan.FromSeconds(10)));
        Assert.DoesNotContain(_store.Runs, r => r.LinkId == later);
        Assert.Equal(["plan.txt", "report.txt"], _files[OnUsb].Keys);
    }

    /// <summary>C2, V1: also when they use different drives, and the backup was due first.</summary>
    [Fact]
    public void ABackupWaitsForWhatIsKeptTheSame()
    {
        var checkpoint = Add(TaskPurpose.Checkpoint, Mine, @"E:\Points");
        var backup = Add(TaskPurpose.Backup, Mine, OnSecond);
        var same = Add(TaskPurpose.Same, Mine, Share);
        _long.UnionWith([checkpoint, backup, same]);
        LookForPlaces();
        _scheduler.Start(Run);
        foreach (var link in new[] { checkpoint, backup, same })
        {
            _scheduler.Need(link);
            Advance(0.5);
        }

        Advance(60);
        Assert.Equal([same], _started.Select(s => s.Link));
        End(same);
        Assert.Contains(backup, _started.Select(s => s.Link));
    }

    /// <summary>R-HLT-003.C7: a run that needs the drive asks the check of it to give way; another check waits, and other drives do not matter.</summary>
    [Fact]
    public void ACheckGivesWayToARunAndToNothingElse()
    {
        var other = Add(TaskPurpose.Backup, Mine, OnSecond);
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        LookForPlaces();
        using var check = _scheduler.AskToRead("the drive", OnUsb).Take(CancellationToken.None);
        using (var second = _scheduler.AskToRead("the drive", OnUsb))
        {
            Assert.False(IsGiven(second));
        }

        using (var free = _scheduler.Ask(TaskOf(other).Task.Id, [other]))
        {
            Assert.True(IsGiven(free));
        }

        Assert.False(check.GiveWay.IsCancellationRequested);

        using var run = _scheduler.Ask(TaskOf(link).Task.Id, [link]);
        Assert.False(IsGiven(run));
        Assert.True(check.GiveWay.IsCancellationRequested);

        check.Dispose();
        Assert.True(IsGiven(run));

        static bool IsGiven(RunRequest request)
        {
            using var soon = new CancellationTokenSource(200);
            try
            {
                request.Take(soon.Token).Dispose();
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }
    }

    /// <summary>C1: a link of a task that runs only on request is not run, whoever tells that it is due.</summary>
    [Fact]
    public void OnRequestNothingRunsByItself()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb, TaskMode.OnRequest);
        Begin();
        _files[Mine]["a.txt"] = new("a", Now);
        _scheduler.Need(link);
        Advance(24 * 3600);
        Assert.Empty(_started);

        var run = Assert.Single(TaskOf(link).Run(null, CancellationToken.None));
        Assert.Equal(RunOutcome.Complete, run.Result?.Outcome);
    }

    /// <summary>R-RUN-002.TC-2 (C3, C5).</summary>
    [Fact]
    public void OneDriveIsUsedByOneRunAtATime()
    {
        var first = Add(TaskPurpose.Backup, Mine, OnUsb);
        var second = Add(TaskPurpose.Backup, Other, OnUsbToo);
        var elsewhere = Add(TaskPurpose.Backup, Other, OnSecond);
        var byHand = Add(TaskPurpose.Backup, Mine, @"E:\ByHand", TaskMode.OnRequest);
        _long.UnionWith([first, second, elsewhere]);
        Begin();
        Advance(5);
        Assert.Equal([first, elsewhere], _started.Select(s => s.Link));

        // By the user: after the one in progress, which goes on, and before the one that waits.
        using var request = _scheduler.Ask(TaskWith(byHand).Id, [byHand]);
        Assert.Throws<OperationCanceledException>(() => request.Take(byHand, new CancellationToken(true)));
        Assert.Equal(2, _started.Count);
        End(first);
        using (var turn = request.Take(byHand, CancellationToken.None))
        {
            Assert.False(turn.IsAutomatic);
            Advance(60);
            Assert.Equal(2, _started.Count);
        }

        Assert.Equal([first, elsewhere, second], _started.Select(s => s.Link));
    }

    /// <summary>C3: the folders of one network computer are one place, also when their shares have other names.</summary>
    [Fact]
    public void OneNetworkComputerIsUsedByOneRunAtATime()
    {
        _ = _files[@"\\NAS\media"];
        var first = Add(TaskPurpose.Backup, Mine, Share);
        var second = Add(TaskPurpose.Backup, Other, @"\\NAS\media");
        _long.UnionWith([first, second]);
        Begin();
        Advance(60);
        Assert.Equal([first], _started.Select(s => s.Link));

        End(first);
        Assert.Equal([first, second], _started.Select(s => s.Link));
    }

    /// <summary>A request that is given up leaves nothing behind that would hold back the others.</summary>
    [Fact]
    public void ARequestThatIsGivenUpHoldsNothingBack()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        Begin(run: false);
        _scheduler.Ask(TaskWith(link).Id, [link]).Dispose(); // given at once, but never taken
        _scheduler.Start(Run);
        Advance(5);
        Assert.Equal([link], _started.Select(s => s.Link));
    }

    /// <summary>R-RUN-002.TC-3 (C6): the pause holds over a restart, and is reminded of once.</summary>
    [Fact]
    public void ThePauseHoldsOverARestart()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        Begin(run: false);
        _scheduler.Pause();
        _scheduler.Start(Run);
        _files[Mine]["a.txt"] = new("a", Now);
        _scheduler.Need(link);
        Advance(3600);

        Restart();
        Advance(23 * 3600 - 1);
        Assert.Empty(_reminders);
        Advance(1);
        Assert.Equal([TimeSpan.FromHours(24)], _reminders);

        Restart();
        Advance(48 * 3600);
        Assert.Single(_reminders);
        Assert.Empty(_started);

        _scheduler.Continue();
        Advance(10);
        Assert.Equal([link], _started.Select(s => s.Link));
        Assert.Equal(["a.txt"], _files[OnUsb].Keys);
    }

    /// <summary>C6: a pause that lasted a day while BackSync was closed is told of when it starts.</summary>
    [Fact]
    public void ALongPauseIsToldOfAfterTheStart()
    {
        _store.ChangeSettings(s => s with { PausedSinceUtc = Now.AddDays(-3) });
        Begin();
        Advance(3600);
        Assert.Single(_reminders);
    }

    /// <summary>C6 holds back only what nobody asked for: "Update now" runs, and a run in progress is finished.</summary>
    [Fact]
    public void ThePauseDoesNotHoldBackTheUser()
    {
        var first = Add(TaskPurpose.Backup, Mine, OnUsb);
        _long.Add(first);
        Begin();
        Advance(5);
        _scheduler.Pause();
        Assert.False(_open[first].Task.IsCompleted);
        End(first);

        Assert.Equal(RunOutcome.Complete, Assert.Single(TaskOf(first).Run(null, CancellationToken.None)).Result?.Outcome);
        Advance(24 * 3600);
        Assert.Single(_started);
    }

    /// <summary>A paused task does not run by itself, the others do.</summary>
    [Fact]
    public void OneTaskCanBePaused()
    {
        var paused = Add(TaskPurpose.Backup, Mine, OnUsb);
        var other = Add(TaskPurpose.Backup, Other, OnSecond);
        TaskOf(paused).Change(t => t with { Paused = true });
        Begin();
        Advance(24 * 3600);
        Assert.DoesNotContain(paused, _started.Select(s => s.Link));
        Assert.Contains(other, _started.Select(s => s.Link));

        TaskOf(paused).Change(t => t with { Paused = false });
        Advance(10);
        Assert.Contains(paused, _started.Select(s => s.Link));
    }

    /// <summary>R-RUN-002.TC-3 (C7): a run of a minute reports at least once a second, with files and bytes.</summary>
    [Fact]
    public void ProgressIsReportedEverySecond()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        Begin(run: false);
        _files[Mine]["film.mp4"] = new("film", Now, Large);
        _files[Mine]["a.txt"] = new("abc", Now);
        List<RunProgress> reports = [];
        _files.BeforeCopy = path =>
        {
            if (path == "film.mp4")
            {
                reports.Clear();
                Advance(60);
                Assert.InRange(reports.Count, 60, 70);
            }
        };

        TaskOf(link).Run(new Reports(reports), CancellationToken.None);

        Assert.Equal("film.mp4", reports[0].File);
        Assert.Equal((2, Large + 3), (reports[0].Total, reports[0].TotalBytes));
        Assert.Equal((2, Large + 3), (reports[^1].Done, reports[^1].DoneBytes));
        var count = reports.Count;
        Advance(60);
        Assert.Equal(count, reports.Count);
    }

    /// <summary>R-RUN-002.TC-3 (C8).</summary>
    [Fact]
    public void TheComputerStaysAwakeOnlyForARunOnMainsPower()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        _long.Add(link);
        Begin();
        Assert.Empty(_power.Awake);
        Advance(5);
        Assert.Equal([true], _power.Awake);

        _power.Now = new(false, 80);
        Assert.Equal([true, false], _power.Awake);
        _power.Now = new(true);
        Assert.Equal([true, false, true], _power.Awake);
        End(link);
        Assert.Equal([true, false, true, false], _power.Awake);
    }

    /// <summary>R-RUN-001.TC-1 (C6).</summary>
    [Fact]
    public void ALargeCopyWaitsWhileTheBatteryIsLow()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        _files[Mine]["film.mp4"] = new("film", Now, Large);
        _files[Mine]["photo.jpg"] = new("photo", Now, 1024 * 1024);
        _power.Now = new(false, 15);
        Begin();
        Advance(3600);

        Assert.Equal(["photo.jpg"], _files[OnUsb].Keys);
        Assert.Equal([("film.mp4", SkipReason.SavesPower)], _ended[^1].Result!.Skipped.Select(s => (s.Path, s.Reason)));
        Assert.Single(_started);

        _power.Now = new(true, 15);
        Advance(5);
        Assert.Equal(["film.mp4", "photo.jpg"], _files[OnUsb].Keys);
    }

    /// <summary>R-RUN-001.TC-1 (C6): not when the user asks for the run, nor with the setting off.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheUserDecidesAboutLargeCopies(bool asks)
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        _files[Mine]["film.mp4"] = new("film", Now, Large);
        _power.Now = new(false, 15);
        Begin();
        Advance(5);
        Assert.Empty(_files[OnUsb]);

        if (asks)
        {
            TaskOf(link).Run(null, CancellationToken.None);
        }
        else
        {
            _scheduler.Change(s => s with { IsEasyOnBattery = false });
            Advance(5);
        }

        Assert.Equal(["film.mp4"], _files[OnUsb].Keys);
    }

    /// <summary>C6 is about a battery below 20 %, and copies above 100 MB.</summary>
    [Theory]
    [InlineData(20, Large, true)]
    [InlineData(19, Large, false)]
    [InlineData(19, Scheduler.LargeCopy, true)]
    [InlineData(19, Scheduler.LargeCopy + 1, false)]
    public void OnlyLargeCopiesAndALowBatteryCount(int percent, long size, bool isCopied)
    {
        Add(TaskPurpose.Same, Mine, OnUsb);
        _files[Mine]["film.mp4"] = new("film", Now, size);
        _power.Now = new(false, percent);
        Begin();
        Advance(5);
        Assert.Equal(isCopied, _files[OnUsb].ContainsKey("film.mp4"));
    }

    /// <summary>
    /// R-BAK-001.C7: the first match asks. No automatic run answers that, and none is made again until the user has.
    /// </summary>
    [Fact]
    public void AFirstMatchWaitsForTheUser()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        _files[Mine]["a.txt"] = new("mine", Now);
        _files[OnUsb]["a.txt"] = new("another", Now.AddDays(-1));
        Begin();
        Advance(5);
        Assert.Equal(RunOutcome.Held, Assert.Single(_ended).Result?.Outcome);

        _files[Mine]["b.txt"] = new("b", Now);
        _notices.Change(Mine, "b.txt");
        Advance(7 * 24 * 3600);
        Restart();
        Advance(24 * 3600);
        Assert.Single(_started);
        Assert.Equal("another", _files[OnUsb]["a.txt"]!.Contents);
        Assert.Equal(["a.txt"], _files[OnUsb].Keys);

        // The user's answer; what follows runs by itself.
        var task = TaskOf(link);
        task.Agree(link, _ended[0].Result!.Held!);
        Assert.Equal(RunOutcome.Complete, Assert.Single(task.Run(null, CancellationToken.None)).Result?.Outcome);
        Assert.Equal("mine", _files[OnUsb]["a.txt"]!.Contents);
        _files[Mine]["c.txt"] = new("c", Now);
        _notices.Change(Mine, "c.txt");
        Advance(60);
        Assert.Contains("c.txt", _files[OnUsb].Keys);
    }

    /// <summary>
    /// R-SAF-002: a large change is held however often it runs by itself, and it does so only with the regular scans.
    /// </summary>
    [Fact]
    public void ALargeChangeStaysHeld()
    {
        Add(TaskPurpose.Backup, Mine, OnUsb);
        Fill(100);
        Begin();
        Advance(5);
        Assert.Equal(100, _files[OnUsb].Count);
        _started.Clear();
        _ended.Clear();

        Remove(60);
        Advance(3 * 24 * 3600);
        Assert.Equal(100, _files[OnUsb].Count);
        Assert.NotEmpty(_ended);
        Assert.All(_ended, e => Assert.Equal(RunOutcome.Held, e.Result?.Outcome));
        Assert.True(_ended.Count < 100, $"{_ended.Count} runs in three days");
    }

    /// <summary>R-SAF-002: what automatic runs remove one by one within an hour is added up.</summary>
    [Fact]
    public void ASlowDeletionIsAddedUpOverAutomaticRuns()
    {
        Add(TaskPurpose.Backup, Mine, OnUsb);
        Fill(60);
        Begin();
        Advance(5);
        _started.Clear();

        // One a minute: each has a run of its own.
        for (var minute = 0; minute < 40; minute++)
        {
            Remove(1);
            Advance(60);
        }

        Assert.True(_started.Count >= 19, $"{_started.Count} runs");
        Assert.Equal(60 - 19, _files[OnUsb].Count);
        Assert.Equal(RunOutcome.Held, _ended[^1].Result?.Outcome);
    }

    /// <summary>
    /// The limit is for an hour. Slower than that nothing asks: each file is still set aside (R-SAF-001).
    /// </summary>
    [Fact]
    public void ADeletionOverManyHoursIsNotAskedAbout()
    {
        Add(TaskPurpose.Backup, Mine, OnUsb);
        Fill(60);
        Begin();
        Advance(5);
        for (var part = 0; part < 3; part++)
        {
            Remove(15);
            Advance(3700);
        }

        Assert.Equal(60 - 45, _files[OnUsb].Count);
        Assert.Equal(45, _files.Aside.Count);
    }

    /// <summary>R-SYN-003: a file with two versions stays a question, however often the folders are run by themselves.</summary>
    [Fact]
    public void AnOpenQuestionIsNotAnsweredByARun()
    {
        var link = Add(TaskPurpose.Same, Mine, OnUsb);
        _files[Mine]["a.txt"] = new("first", Now);
        Begin();
        Advance(5);
        _files[Mine]["a.txt"] = new("mine", Now.AddSeconds(1));
        _files[OnUsb]["a.txt"] = new("on the drive", Now.AddSeconds(2));
        for (var hour = 0; hour < 48; hour++)
        {
            _files[Mine][$"{hour}.txt"] = new("x", Now);
            _notices.Change(Mine, $"{hour}.txt");
            Advance(3600);
        }

        Assert.Contains("47.txt", _files[OnUsb].Keys);
        Assert.Equal(("mine", "on the drive"), (_files[Mine]["a.txt"]!.Contents, _files[OnUsb]["a.txt"]!.Contents));
        Assert.Null(Assert.Single(_store.GetQuestions()).Answer);
        Assert.Equal(link, _store.GetQuestions()[0].LinkId);
    }

    /// <summary>R-PLC-004.C5: a drive that is let go is not taken again.</summary>
    [Fact]
    public void ADriveThatIsLetGoIsLeftAlone()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        Begin();
        Advance(5);
        Assert.Equal([link], _started.Select(s => s.Link));

        Assert.Equal(UnplugResult.Released, _work.Unplug(_store.GetPlaces().First(p => p.DriveId is not null).DriveId!.Value));
        _files[Mine]["a.txt"] = new("a", Now);
        _notices.Change(Mine, "a.txt");
        _scheduler.Need(link);
        Advance(3600);
        Assert.Single(_started);
        Assert.Empty(_files[OnUsb]);
    }

    /// <summary>R-CPY-001.C4: the retry for files in use also runs for a task on request, but not during a pause.</summary>
    [Fact]
    public void ARetryIsTheRestOfARunThatWasAskedFor()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb, TaskMode.OnRequest);
        Begin();
        _scheduler.Pause();
        _scheduler.TryAgain(link);
        Advance(3600);
        Assert.Empty(_started);

        _scheduler.Continue();
        Assert.Equal([link], _started.Select(s => s.Link));
        Advance(3600);
        Assert.Single(_started);
    }

    /// <summary>A run that cannot start is tried again after some time, and does not hold up the others.</summary>
    [Fact]
    public void ARunThatCannotStartHoldsUpNothing()
    {
        var broken = Add(TaskPurpose.Same, Mine, OnUsb);
        var other = Add(TaskPurpose.Backup, Other, OnUsbToo);
        Begin(run: false);
        _mayFail = true;
        List<TimeSpan> tries = [];
        _scheduler.Start(turn =>
        {
            if (turn.LinkId != broken)
            {
                return Run(turn);
            }

            tries.Add(Elapsed);
            return tries.Count % 2 == 0 ? Task.FromResult(false) : throw new InvalidOperationException("no");
        });
        Advance(30);
        Assert.Equal([other], _started.Select(s => s.Link));
        Assert.InRange(tries.Count, 2, 4);
    }

    /// <summary>SCR-TASK-01.S3: a removed task runs no more, and every file, marker and set-aside file stays.</summary>
    [Fact]
    public void RemovingATaskLeavesTheFiles()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        _files[Mine]["a.txt"] = new("a", Now);
        Begin();
        Advance(5);
        var markers = _files.Markers.ToList();

        TaskOf(link).Remove(CancellationToken.None);
        _files[Mine]["b.txt"] = new("b", Now);
        _scheduler.Need(link);
        Advance(24 * 3600);

        Assert.Empty(_store.GetTasks());
        Assert.Single(_started);
        Assert.Equal(["a.txt", "b.txt"], _files[Mine].Keys);
        Assert.Equal(["a.txt"], _files[OnUsb].Keys);
        Assert.Equal(markers, _files.Markers);
        Assert.Empty(_notices.Watched);
    }

    /// <summary>The run of another task can take hours, and has nothing to do with this one.</summary>
    [Fact]
    public async Task RemovingATaskDoesNotWaitForAnotherOnTheSameDrive()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        var other = Add(TaskPurpose.Backup, Other, OnUsbToo);
        Begin(run: false);
        using var request = _scheduler.Ask(TaskWith(other).Id, [other]);
        using var turn = request.Take(other, CancellationToken.None);

        await Task.Run(() => TaskOf(link).Remove(CancellationToken.None)).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal([other], _store.GetTasks().SelectMany(t => t.Links).Select(l => l.Id));
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    private TimeSpan Elapsed => _time.GetUtcNow() - Noon;

    private void Advance(double seconds) => _time.Advance(TimeSpan.FromSeconds(seconds));

    private (ChangeFinder Finder, Scheduler Scheduler) Open()
    {
        var finder = new ChangeFinder(_store, _places, _work, _files, _notices, _time);
        finder.Failed += e => throw new InvalidOperationException("The finder failed.", e);
        var scheduler = new Scheduler(_store, _places, _work, _power, _time, finder);
        scheduler.PausedLong += () => _reminders.Add(Elapsed);
        scheduler.Failed += e =>
        {
            if (!_mayFail)
            {
                throw new InvalidOperationException("The scheduler failed.", e);
            }
        };
        _finders.Add(finder);
        _schedulers.Add(scheduler);
        return (finder, scheduler);
    }

    /// <summary>Starts it as the app does: once the places are looked for.</summary>
    private void Begin(bool run = true)
    {
        LookForPlaces();
        _finder.Start();
        if (run)
        {
            _scheduler.Start(Run);
        }
    }

    private void Restart()
    {
        _scheduler.Dispose();
        _finder.Dispose();
        _engine.Scanned -= _finder.Scanned;
        (_finder, _scheduler) = Open();
        _engine.Scanned += _finder.Scanned;
        Begin();
    }

    private Task<bool> Run(Turn turn)
    {
        _started.Add((turn.LinkId, Elapsed));
        if (_long.Contains(turn.LinkId))
        {
            _finder.Begun(turn.LinkId);
            return (_open[turn.LinkId] = new()).Task;
        }

        TaskOf(turn.LinkId).Run(null, CancellationToken.None, _ended.Add, turn);
        return Task.FromResult(true);
    }

    private void End(Guid link)
    {
        _finder.Ended(link, new RunResult(RunOutcome.Complete, 0, 0, []));
        var context = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(null); // so that what waits goes on in this thread
        _open[link].SetResult(true);
        SynchronizationContext.SetSynchronizationContext(context);
        Advance(0);
    }

    private SyncTask TaskWith(Guid link) => _store.GetTasks().Single(t => t.Links.Any(l => l.Id == link));

    private StoredTask TaskOf(Guid link) =>
        new(_store, _places, _work, new FileMover().SetAside, _engine, _time, _scheduler, TaskWith(link).Id, _finder);

    private Guid Add(TaskPurpose purpose, string source, string destination, TaskMode mode = TaskMode.Automatic)
    {
        _ = _files[destination];
        var link = new Link(Guid.NewGuid(), Place(destination, PlaceSide.Destination), 7, Now);
        _store.SaveTask(new SyncTask(
            Guid.NewGuid(), "Task", purpose, mode, null, 30, [], false, Place(source, PlaceSide.Source), [link]));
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
        _folders.Refused[Share] = PlaceState.Away;
        LookForPlaces();
    }

    private void SetPresent()
    {
        _partitions.Connected.AddRange([Usb, Second]);
        _folders.Refused.Clear();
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

    private void Fill(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _files[Mine][$"{i:000}.txt"] = new($"{i}", Now);
        }
    }

    /// <summary>Removes the first files of the original, as a program does.</summary>
    private void Remove(int count)
    {
        foreach (var path in _files[Mine].Keys.Take(count).ToList())
        {
            _files[Mine].Remove(path);
            _notices.Change(Mine, path);
        }
    }

    private sealed class Reports(List<RunProgress> to) : IProgress<RunProgress>
    {
        public void Report(RunProgress value) => to.Add(value);
    }
}
