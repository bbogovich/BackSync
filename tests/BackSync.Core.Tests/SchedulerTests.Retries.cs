namespace BackSync.Core.Tests;

/// <content>R-RUN-002.TC-7 (C1, C6, C10): the rest of a run for files that were in use, when a place is away as it falls due.</content>
public sealed partial class SchedulerTests
{
    private const int Day = 24 * 3600;

    [Fact]
    public void ARetryOfATaskOnRequestWaitsForItsPlace()
    {
        var link = AddOnRequest();
        SetAway();
        _scheduler.TryAgain(link);
        Advance(3600);
        Assert.Empty(_started);

        SetPresent();
        Assert.Empty(_started); // others may arrive with it
        Advance(10);
        Assert.Equal([(link, TimeSpan.FromSeconds(3602))], _started);
        Assert.Equal(RunOutcome.Complete, Assert.Single(_ended).Result?.Outcome);

        // Only what was owed: a drive that comes and goes starts nothing more.
        ComeAndGo(5, 60);
        Assert.Single(_started);
    }

    [Fact]
    public void ARetryThatWaitsForItsPlaceDoesNotLookAllTheTime()
    {
        var link = AddOnRequest();
        SetAway();
        _scheduler.TryAgain(link);
        Advance(60);
        var calls = _time.Calls;
        Advance(60 * Day);
        Assert.Equal(calls, _time.Calls);

        SetPresent();
        Advance(10);
        Assert.Equal([link], _started.Select(s => s.Link));
    }

    [Fact]
    public void ADriveThatComesAndGoesDoesNotStartTheRetryEachTime()
    {
        var link = AddOnRequest();
        SetAway();
        _scheduler.TryAgain(link);
        ComeAndGo(5, 1); // never there long enough
        Assert.Empty(_started);

        ComeAndGo(5, 60);
        Assert.Equal([link], _started.Select(s => s.Link));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ARetryWaitsForItsPlaceAndForTheEndOfAPause(bool isBackFirst)
    {
        var link = AddOnRequest();
        SetAway();
        _scheduler.TryAgain(link);
        Advance(60);
        _scheduler.Pause();
        if (isBackFirst)
        {
            SetPresent();
            Advance(3600);
            Assert.Empty(_started);
            _scheduler.Continue();
        }
        else
        {
            _scheduler.Continue();
            Advance(3600);
            Assert.Empty(_started);
            SetPresent();
        }

        Advance(3600);
        Assert.Equal([link], _started.Select(s => s.Link));
    }

    [Fact]
    public void ATaskOnRequestThatIsOwedNothingDoesNotRunWhenItsDriveComesBack()
    {
        AddOnRequest();
        ComeAndGo(3, 3600);
        Assert.Empty(_started);
    }

    [Fact]
    public void ARetryOfAnAutomaticTaskRunsOnceWhenItsPlaceIsBack()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        Begin();
        Advance(10);
        _started.Clear();
        SetAway();
        _scheduler.TryAgain(link);
        Advance(60);

        SetPresent();
        Advance(60);
        Assert.Equal([link], _started.Select(s => s.Link));
    }

    [Fact]
    public void ARetryOfAnAutomaticTaskThatFindsItsPlaceAwayRunsOnceToo()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb);
        Begin();
        Advance(10);
        _ended.Clear();
        _partitions.Connected.Clear();
        _scheduler.TryAgain(link);
        Advance(3600);
        SetPresent();
        Advance(60);
        Assert.Equal([RunOutcome.NotStarted, RunOutcome.Complete], _ended.Select(r => r.Result?.Outcome));
    }

    [Fact]
    public void ARunOfTheUserDoesWhatTheRetryWasFor()
    {
        var link = AddOnRequest();
        SetAway();
        _scheduler.TryAgain(link);
        Advance(60);
        SetPresent();

        TaskOf(link).Run(null, CancellationToken.None, _ended.Add);
        ComeAndGo(3, 60);
        Assert.Equal(RunOutcome.Complete, Assert.Single(_ended).Result?.Outcome);
        Assert.Empty(_started);
    }

    [Fact]
    public void ARetryIsForgottenWithItsTask()
    {
        var link = AddOnRequest();
        SetAway();
        _scheduler.TryAgain(link);
        Advance(60);
        TaskOf(link).Remove(CancellationToken.None);
        ComeAndGo(3, 60);
        Assert.Empty(_started);
    }

    [Fact]
    public void ARetryOfATaskThatBecomesAutomaticIsNotRunBesidesIt()
    {
        var link = AddOnRequest();
        SetAway();
        _scheduler.TryAgain(link);
        Advance(60);
        _store.SaveTask(TaskWith(link) with { Mode = TaskMode.Automatic });
        _finder.Read();
        SetPresent();
        Advance(60);
        Assert.Equal([link], _started.Select(s => s.Link));
    }

    /// <summary>Windows does not let go of the drive, so it never was away and nothing tells that it is back.</summary>
    [Fact]
    public void ARetryRunsWhenItsDriveIsNotLetGoAfterAll()
    {
        var link = AddOnRequest();
        _removal.Allows = false;
        _removal.DuringEject = () =>
        {
            _scheduler.TryAgain(link);
            Advance(5);
        };
        Assert.Equal(UnplugResult.InUse, _work.Unplug(_store.GetDrives()[0].Id));
        Assert.Empty(_started);

        Advance(15);
        Assert.Equal([link], _started.Select(s => s.Link));
    }

    [Fact]
    public void ARetryLeavesADriveAloneThatWasLetGo()
    {
        var link = AddOnRequest();
        Assert.Equal(UnplugResult.Released, _work.Unplug(_store.GetDrives()[0].Id));
        LookForPlaces();
        _scheduler.TryAgain(link);
        Advance(60);
        var calls = _time.Calls;
        Advance(Day);
        Assert.Empty(_started);
        Assert.Equal(calls, _time.Calls);

        SetAway();
        SetPresent();
        Advance(10);
        Assert.Equal([link], _started.Select(s => s.Link));
    }

    /// <summary>A network computer that was switched off counts as there until somebody looks: the retry itself finds out.</summary>
    [Fact]
    public void ARetryThatFindsItsPlaceAwayIsStillOwed()
    {
        var link = AddOnRequest();
        _partitions.Connected.Clear();
        _scheduler.TryAgain(link);
        Advance(3600);
        Assert.Equal([RunOutcome.NotStarted], _ended.Select(r => r.Result?.Outcome));

        SetPresent();
        ComeAndGo(3, 60);
        Assert.Equal([RunOutcome.NotStarted, RunOutcome.Complete], _ended.Select(r => r.Result?.Outcome));
    }

    private Guid AddOnRequest()
    {
        var link = Add(TaskPurpose.Backup, Mine, OnUsb, TaskMode.OnRequest);
        Begin();
        return link;
    }

    /// <summary>The drives go away and come back, each time for so many seconds.</summary>
    private void ComeAndGo(int times, double seconds)
    {
        for (var i = 0; i < times; i++)
        {
            SetAway();
            Advance(seconds);
            SetPresent();
            Advance(seconds);
        }
    }
}
