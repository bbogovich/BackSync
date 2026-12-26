namespace BackSync.Core.Tests;

/// <summary>What SCR-PLACE-01 shows, from what the last look found.</summary>
public sealed class PlaceListTests : IDisposable
{
    private static readonly Partition Usb = new(@"E:\", "BACKUP_A", "5A2C-91F4", "WD-1", "My Passport", "NTFS", 2_000);

    private readonly MemoryPlaces _files = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly DriveRegistry _drives;
    private readonly PlaceRegistry _places;
    private readonly List<string> _asked = [];
    private readonly PlaceList _list;

    public PlaceListTests()
    {
        _drives = new DriveRegistry(_store, _partitions, _files, _files, TimeProvider.System);
        _places = new PlaceRegistry(_store, _files, _files, new FakeNetwork(), _drives, TimeProvider.System);
        _list = new PlaceList(_store, _drives, _places, new Room(_asked));
        _partitions.Connected.Add(Usb);
    }

    public void Dispose() => _store.Dispose();

    private Guid Add(string folder)
    {
        _ = _files[folder];
        return _places.Choose(folder, TaskPurpose.Backup, PlaceSide.Destination).Place!.Id;
    }

    private void AddTask(string name, Guid source, Guid destination) => _store.SaveTask(new SyncTask(
        Guid.NewGuid(), name, TaskPurpose.Backup, default, null, 30, [], false, source,
        [new Link(Guid.NewGuid(), destination, 7, DateTime.UnixEpoch)]));

    /// <summary>E1, E2: a card for each drive, however many folders are on it, and for each network place.</summary>
    [Fact]
    public void ThereIsACardForEachDriveAndNetworkPlace()
    {
        var (computer, photos, letters, nas) = (Add(@"C:\Mine"), Add(@"E:\Photos"), Add(@"E:\Letters"), Add(@"\\nas\backup"));
        AddTask("Photos", computer, photos);
        AddTask("Letters", computer, letters);
        AddTask("NAS", photos, nas);

        var cards = _list.Read();

        Assert.Equal([_store.GetDrives()[0].Name, "backup"], cards.Select(c => c.Name));
        var (drive, network) = (cards[0], cards[1]);
        Assert.Equal((PlaceState.Present, new DriveRoom(1, 2)), (drive.State, drive.Room!));
        Assert.Equal(["Photos", "Letters", "NAS"], drive.UsedBy);
        Assert.Equal((PlaceState.Present, @"\\nas\backup", null, null), (network.State, network.Address, network.Room, network.Drive));
        Assert.Equal(["NAS"], network.UsedBy);
        Assert.Equal([@"E:\"], _asked);
    }

    /// <summary>S1: away since the last of its folders was seen, and the room of a drive that is away is not asked for.</summary>
    [Fact]
    public void ADriveThatIsAwayHasATimeAndNoRoom()
    {
        var place = Add(@"E:\Photos");
        _partitions.Connected.Clear();
        _places.Look(place);

        var card = Assert.Single(_list.Read());

        Assert.Equal((PlaceState.Away, null), (card.State, card.Room));
        Assert.Equal(_store.GetPlaces()[0].LastSeenUtc, card.LastSeenUtc);
        Assert.NotNull(card.LastSeenUtc);
        Assert.Empty(_asked);
    }

    private sealed class Room(List<string> asked) : IDriveRoom
    {
        public DriveRoom? RoomOn(string folder)
        {
            asked.Add(folder);
            return new DriveRoom(1, 2);
        }

        public string? FormatOf(string folder) => throw new NotSupportedException();
    }
}
