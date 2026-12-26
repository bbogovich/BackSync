namespace BackSync.Core.Tests;

/// <summary>R-PLC-003.TC-1 to TC-3: drives and the NAS come and go, with made-up Windows and clock.</summary>
public sealed class PlaceWatcherTests : IDisposable
{
    private const string Nas = @"\\nas\backup";
    private static readonly DateTimeOffset Noon = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
    private static readonly Partition Usb = new(@"E:\", "BACKUP_A", "5A2C-91F4", "WD-1", "My Passport", "NTFS", 2_000);
    private static readonly Partition UsbLocked = new(@"E:\", "", "", "WD-1", "My Passport", "", 0) { IsLocked = true };

    private readonly FakeTime _time = new(Noon);
    private readonly MemoryPlaces _files = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly FakeNotices _notices = new();
    private readonly FakeNetwork _network = new();
    private readonly FakeFolders _folders;
    private readonly DriveRegistry _drives;
    private readonly PlaceRegistry _places;
    private readonly PlaceWatcher _watcher;

    public PlaceWatcherTests()
    {
        _folders = new FakeFolders(_files);
        var guarded = new NetworkFolders(_folders, _network, _network, _time);
        _drives = new DriveRegistry(_store, _partitions, guarded, _files, _time);
        _places = new PlaceRegistry(_store, guarded, _files, _network, _drives, _time);
        _watcher = new PlaceWatcher(_store, _places, _drives, _partitions, _notices, _network, _time);
    }

    public void Dispose()
    {
        _watcher.Dispose();
        _folders.Dispose();
        _store.Dispose();
    }

    private Guid AddDrivePlace()
    {
        _partitions.Connected.Add(Usb);
        _ = _files[@"E:\Photos"];
        return _places.Choose(@"E:\Photos", TaskPurpose.Backup, PlaceSide.Destination).Place!.Id;
    }

    private Guid AddNasPlace(string folder = Nas)
    {
        _network.Answering.Add("nas");
        _ = _files[folder];
        return _places.Choose(folder, TaskPurpose.Backup, PlaceSide.Destination).Place!.Id;
    }

    private PlaceState? StateOf(Guid place) => _places.Last(place)?.State;

    private void Start()
    {
        _watcher.Start();
        _time.Advance(TimeSpan.Zero);
    }

    /// <summary>TC-1 (C1, C2): a drive is present within 10 seconds of the notice.</summary>
    [Fact]
    public void ADriveIsRecognisedWithin10SecondsOfTheNotice()
    {
        var place = AddDrivePlace();
        _partitions.Connected.Clear();
        Start();
        Assert.Equal(PlaceState.Away, StateOf(place));
        _time.Advance(TimeSpan.FromSeconds(1));

        _partitions.Connected.Add(Usb);
        _notices.GivePartitions();
        _time.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(PlaceState.Present, StateOf(place));
    }

    /// <summary>C2: Windows can offer a partition a moment before it can be read.</summary>
    [Fact]
    public void ADriveThatIsNotReadyAtTheNoticeIsRecognisedWithin10Seconds()
    {
        var place = AddDrivePlace();
        _partitions.Connected.Clear();
        Start();

        _notices.GivePartitions();
        _time.Advance(TimeSpan.FromSeconds(1));
        _partitions.Connected.Add(Usb);
        _time.Advance(TimeSpan.FromSeconds(9));

        Assert.Equal(PlaceState.Present, StateOf(place));
    }

    /// <summary>TC-1 (C1): without a notice the comparison finds it, at most 30 seconds later.</summary>
    [Fact]
    public void ALostNoticeIsMadeUpForByTheNextComparison()
    {
        var place = AddDrivePlace();
        Start();
        Assert.Equal(PlaceState.Present, StateOf(place));

        _partitions.Connected.Clear();
        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(PlaceState.Away, StateOf(place));

        _partitions.Connected.Add(Usb);
        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(PlaceState.Present, StateOf(place));
    }

    /// <summary>C1: after sleep it is compared at once.</summary>
    [Fact]
    public void AfterSleepItLooksAtOnce()
    {
        var (drive, nas) = (AddDrivePlace(), AddNasPlace());
        Start();
        _time.Advance(TimeSpan.FromSeconds(1));
        _partitions.Connected.Clear();
        _network.Answering.Clear();

        _watcher.LookNow();
        _time.Advance(TimeSpan.Zero);

        Assert.Equal((PlaceState.Away, PlaceState.Away), (StateOf(drive), StateOf(nas)));
    }

    /// <summary>A comparison that finds nothing new does not wake a drive that sleeps.</summary>
    [Fact]
    public void DrivesAreAskedOnlyWhenTheListHasChanged()
    {
        AddDrivePlace();
        Start();
        _time.Advance(TimeSpan.FromSeconds(3));
        var asked = _partitions.Asked;
        _time.Advance(TimeSpan.FromHours(1));

        Assert.Equal(asked, _partitions.Asked);
    }

    [Fact]
    public void AChangeIsToldOnceAndTheTimeItWentAwayIsKept()
    {
        var place = AddDrivePlace();
        Start();
        var told = new List<PlaceState?>();
        _places.Changed += id => told.Add(StateOf(id));

        _time.Advance(TimeSpan.FromHours(1));
        _partitions.Connected.Clear();
        _notices.GivePartitions();
        _time.Advance(TimeSpan.FromHours(1));

        Assert.Equal([PlaceState.Away], told);
        Assert.Equal(Noon.UtcDateTime.AddHours(1), _places.Last(place)!.LastSeenUtc);
        Assert.Equal(Noon.UtcDateTime.AddHours(1), _store.GetPlaces()[0].LastSeenUtc);
    }

    /// <summary>TC-2 (C3, C4): no file is accessed while the computer does not answer.</summary>
    [Fact]
    public void WithoutAnAnswerNoFileIsAccessed()
    {
        var place = AddNasPlace();
        _network.Answering.Clear();
        _folders.Looked.Clear();
        Start();
        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(PlaceState.Away, StateOf(place));
        Assert.Null(_places.Resolve(place));
        Assert.Empty(_folders.Looked);

        _network.Answering.Add("nas");
        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(PlaceState.Present, StateOf(place));
    }

    /// <summary>TC-2 (C9): a NAS that is present is only probed, so that its disks can sleep.</summary>
    [Fact]
    public void ANasThatIsPresentIsOnlyProbed()
    {
        var place = AddNasPlace();
        Start();
        _time.Advance(TimeSpan.FromSeconds(5));
        _folders.Looked.Clear();
        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(PlaceState.Present, StateOf(place));
        Assert.Empty(_folders.Looked);
    }

    /// <summary>C3: a change of the network is acted on at once.</summary>
    [Fact]
    public void AChangeOfTheNetworkIsActedOnAtOnce()
    {
        var place = AddNasPlace();
        Start();
        _time.Advance(TimeSpan.FromSeconds(1));
        _network.Answering.Clear();
        _notices.GiveNetwork();
        _time.Advance(TimeSpan.Zero);

        Assert.Equal(PlaceState.Away, StateOf(place));
    }

    /// <summary>TC-2 (C4): an access that never returns makes the place away after 20 seconds, and holds nothing else up.</summary>
    [Fact]
    public async Task AnAccessThatNeverReturnsHoldsNothingElseUp()
    {
        var (drive, nas) = (AddDrivePlace(), AddNasPlace());
        _folders.Hang(Nas);
        _folders.Looked.Clear();
        _time.ForgetTimers();
        var resolving = Task.Run(() => _places.Resolve(nas));
        _time.WaitForTimer();

        // Meanwhile a drive is used as always.
        Assert.Equal(@"E:\Photos", _places.Resolve(drive));
        _time.Advance(TimeSpan.FromSeconds(19));
        Assert.False(resolving.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Null(await resolving.WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.Equal(PlaceState.Away, StateOf(nas));

        // While it hangs there is no second access, so that threads do not pile up.
        Assert.Null(_places.Resolve(nas));
        Assert.Single(_folders.Looked, Nas);

        _folders.Return();
        Assert.True(SpinWait.SpinUntil(() => _places.Resolve(nas) == Nas, TimeSpan.FromSeconds(30)));
    }

    /// <summary>A letter that other software connects has no address: the access itself is the test.</summary>
    [Fact]
    public void ALetterWithoutAnAddressIsTriedWithoutAProbe()
    {
        _network.Letters["N:"] = null;
        var place = AddNasPlace(@"N:\backup");
        Start();
        Assert.Equal(PlaceState.Present, StateOf(place));

        _files.Remove(@"N:\backup");
        _time.Advance(TimeSpan.FromSeconds(30));

        Assert.Equal(PlaceState.Away, StateOf(place));
        Assert.Empty(_network.Probed);
    }

    /// <summary>TC-3 (C5): a locked drive is told apart, and recognised by itself once it is unlocked.</summary>
    [Fact]
    public void ALockedDriveIsRecognisedOnceItIsUnlocked()
    {
        var place = AddDrivePlace();
        _partitions.Connected[0] = UsbLocked;
        var before = _store.GetDrives()[0];
        _files.WrittenRoots.Clear();
        Start();

        Assert.Equal(PlaceState.Locked, StateOf(place));
        Assert.Empty(_files.WrittenRoots);
        Assert.Equal(before, _store.GetDrives()[0]);

        // Windows gives no notice, and the letter stays the same.
        _partitions.Connected[0] = Usb;
        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(PlaceState.Present, StateOf(place));
    }

    /// <summary>TC-3 (C6, C7): the two refusals are told apart, and nothing is written because of them.</summary>
    [Theory]
    [InlineData(PlaceState.SignInNeeded)]
    [InlineData(PlaceState.Blocked)]
    public void ARefusalOfTheNasIsToldApart(PlaceState refusal)
    {
        var place = AddNasPlace();
        var before = _store.GetPlaces()[0];
        _files.WrittenRoots.Clear();
        _folders.Refused[Nas] = refusal;
        Start();

        Assert.Equal(refusal, StateOf(place));
        Assert.Empty(_files.WrittenRoots);
        Assert.Equal(before, _store.GetPlaces()[0]);

        _folders.Refused.Clear();
        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(PlaceState.Present, StateOf(place));
    }

    /// <summary>R-PLC-002.C4: the place waits for the answer; it is not just away (ST-1.S4).</summary>
    [Fact]
    public void APlaceOnADriveInQuestionIsUnsure()
    {
        var place = AddDrivePlace();
        _files.DriveMarkers.Clear();
        _partitions.Connected[0] = Usb with { HardwareSerial = "OTHER" };
        Start();

        Assert.Equal(PlaceState.Unsure, StateOf(place));
    }

    /// <summary>An error on one look must not end the watching.</summary>
    [Fact]
    public void AnErrorIsToldAndTheNextLookIsMade()
    {
        var place = AddDrivePlace();
        var errors = new List<Exception>();
        _watcher.Failed += errors.Add;
        _partitions.Error = new InvalidOperationException();
        Start();
        _partitions.Error = null;
        _time.Advance(TimeSpan.FromSeconds(30));

        Assert.Single(errors);
        Assert.Equal(PlaceState.Present, StateOf(place));
    }
}
