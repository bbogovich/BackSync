namespace BackSync.Core.Tests;

/// <summary>R-PLC-001 with folders and a Windows layer that exist only in memory.</summary>
public sealed class PlaceRegistryTests : IDisposable
{
    private readonly MemoryPlaces _folders = new();
    private readonly MemoryStore _store = new();
    private readonly FakeLetters _letters = new();
    private readonly PlaceRegistry _registry;

    public PlaceRegistryTests() => _registry = StartBackSync();

    private PlaceRegistry StartBackSync() => new(
        _store, _folders, _folders, _letters,
        new DriveRegistry(_store, new FakePartitions(), _folders, _folders, TimeProvider.System), TimeProvider.System);

    public void Dispose() => _store.Dispose();

    private PlaceChoice Destination(string folder) => _registry.Choose(folder, TaskPurpose.Backup, PlaceSide.Destination);

    private PlaceChoice Original(string folder) => _registry.Choose(folder, TaskPurpose.Backup, PlaceSide.Source);

    private void Make(params string[] folders)
    {
        foreach (var folder in folders)
        {
            _ = _folders[folder];
        }
    }

    /// <summary>R-PLC-001.TC-1, first part: a new marker, and the same place for a second task.</summary>
    [Fact]
    public void AChosenFolderIsMarkedOnceAndFoundAgain()
    {
        Make(@"C:\Letters");

        var first = Destination(@"C:\Letters").Place!;
        var second = Original(@"C:\Letters\").Place!;

        Assert.Equal(first.Id, _folders.Markers[@"C:\Letters"]);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.Id, Assert.Single(_store.GetPlaces()).Id);
        Assert.Equal((PlaceKind.Computer, "Letters", true), (first.Kind, first.Name, first.HasMarker));
        Assert.Equal(@"C:\Letters", _registry.Resolve(first.Id));
    }

    /// <summary>M-PLC-1: a place is seen each time a run uses it, and not while it is away.</summary>
    [Fact]
    public void TheTimeAPlaceWasLastSeenIsKept()
    {
        Make(@"C:\Letters");
        var place = Destination(@"C:\Letters").Place!;
        _store.SavePlace(place with { LastSeenUtc = DateTime.UnixEpoch });

        // It went away while BackSync was not running, so nobody knows when.
        _folders.Markers.Remove(@"C:\Letters");
        var registry = StartBackSync();
        registry.Resolve(place.Id);
        Assert.Equal(DateTime.UnixEpoch, Assert.Single(_store.GetPlaces()).LastSeenUtc);

        _folders.Markers[@"C:\Letters"] = place.Id;
        registry.Resolve(place.Id);
        Assert.True(Assert.Single(_store.GetPlaces()).LastSeenUtc > DateTime.UnixEpoch);
    }

    /// <summary>R-PLC-001.TC-1, second part: without the marker, or with another one, the place is away.</summary>
    [Fact]
    public void WithoutItsOwnMarkerAPlaceIsAway()
    {
        Make(@"C:\Letters");
        _folders[@"C:\Letters"]["a.txt"] = new("a", DateTime.UnixEpoch);
        var place = Destination(@"C:\Letters").Place!;

        _folders.Markers.Remove(@"C:\Letters");
        Assert.Null(_registry.Resolve(place.Id));

        _folders.Markers[@"C:\Letters"] = Guid.NewGuid();
        Assert.Null(_registry.Resolve(place.Id));

        _folders.Markers[@"C:\Letters"] = place.Id;
        Assert.NotNull(_registry.Resolve(place.Id));

        _folders.Remove(@"C:\Letters");
        Assert.Null(_registry.Resolve(place.Id));
    }

    /// <summary>R-PLC-001.TC-2: the network address is stored when Windows can name it, and the letter otherwise.</summary>
    [Fact]
    public void ALetterIsStoredAsItsNetworkAddressWhenThereIsOne()
    {
        _letters.Network["N:"] = @"\\nas\docs";
        _letters.Network["W:"] = null;
        Make(@"N:\Letters", @"\\nas\docs\Letters", @"N:\", @"\\nas\docs", @"W:\Archive");

        var letters = Destination(@"N:\Letters").Place!;
        var archive = Destination(@"W:\Archive").Place!;
        var share = Destination(@"N:\").Place!;

        Assert.Equal((@"\\nas\docs\Letters", PlaceKind.Network), (letters.Location, letters.Kind));
        Assert.Equal((@"W:\Archive", PlaceKind.Network), (archive.Location, archive.Kind));
        Assert.Equal((@"\\nas\docs", "docs"), (share.Location, share.Name));
        Assert.Equal(@"\\nas\docs\Letters", _registry.Resolve(letters.Id));
    }

    /// <summary>R-PLC-001.TC-2 (C1): every kind of folder is accepted, also the whole of a drive.</summary>
    [Theory]
    [InlineData(@"D:\Photos", PlaceKind.Computer, "Photos")]
    [InlineData(@"\\nas\photos\2020", PlaceKind.Network, "2020")]
    [InlineData(@"E:\", PlaceKind.Computer, @"E:\")]
    [InlineData("/home/ann/photos", PlaceKind.Computer, "photos")]
    public void AnyFolderIsAccepted(string folder, PlaceKind kind, string name)
    {
        Make(folder);

        var place = Destination(folder).Place!;

        Assert.Equal((folder, kind, name), (place.Location, place.Kind, place.Name));
    }

    [Fact]
    public void AnAddressThatIsNoNetworkPathIsNotUsed()
    {
        _letters.Network["V:"] = "Some Provider";
        Make(@"V:\a");

        Assert.Equal(@"V:\a", Destination(@"V:\a").Place!.Location);
    }

    /// <summary>R-PLC-001.TC-3, first part: what must be written to and cannot be is refused.</summary>
    [Theory]
    [InlineData(TaskPurpose.Backup, PlaceSide.Destination)]
    [InlineData(TaskPurpose.Checkpoint, PlaceSide.Destination)]
    [InlineData(TaskPurpose.Same, PlaceSide.Source)]
    [InlineData(TaskPurpose.Same, PlaceSide.Destination)]
    public void AFolderThatMustBeWrittenToIsRefusedWhenItCannotBe(TaskPurpose purpose, PlaceSide side)
    {
        Make(@"C:\Marked", @"C:\Bare");
        _folders.Markers[@"C:\Marked"] = Guid.NewGuid();
        _folders.ReadOnly.UnionWith([@"C:\Marked", @"C:\Bare"]);

        Assert.Equal(new PlaceChoice(null, PlaceRefusal.CannotWrite), _registry.Choose(@"C:\Marked", purpose, side));
        Assert.Equal(new PlaceChoice(null, PlaceRefusal.CannotWrite), _registry.Choose(@"C:\Bare", purpose, side));
        Assert.Empty(_store.GetPlaces());
    }

    /// <summary>R-PLC-001.TC-3, second part: a read-only original is accepted, and away when it reads as empty.</summary>
    [Theory]
    [InlineData(TaskPurpose.Backup)]
    [InlineData(TaskPurpose.Checkpoint)]
    public void AReadOnlyOriginalIsAwayWhenItIsEmpty(TaskPurpose purpose)
    {
        _folders[@"C:\Music"]["a.mp3"] = new("a", DateTime.UnixEpoch);
        _folders.ReadOnly.Add(@"C:\Music");

        var place = _registry.Choose(@"C:\Music", purpose, PlaceSide.Source).Place!;

        Assert.False(place.HasMarker);
        Assert.Equal(@"C:\Music", _registry.Resolve(place.Id));
        _folders[@"C:\Music"].Clear();
        Assert.Null(_registry.Resolve(place.Id));
        _folders.Remove(@"C:\Music");
        Assert.Null(_registry.Resolve(place.Id));
    }

    [Fact]
    public void AReadOnlyOriginalIsOnePlaceForAllTasksAndIsMarkedOnceItCanBe()
    {
        _folders[@"C:\Music"]["a.mp3"] = new("a", DateTime.UnixEpoch);
        _folders.ReadOnly.Add(@"C:\Music");
        var first = Original(@"C:\Music").Place!;
        Assert.Equal(first.Id, Original(@"C:\Music").Place!.Id);

        _folders.ReadOnly.Clear();
        var marked = Destination(@"C:\Music").Place!;

        Assert.Equal((first.Id, true), (marked.Id, marked.HasMarker));
        Assert.Single(_store.GetPlaces());
    }

    [Fact]
    public void AMissingFolderIsRefusedAndNotMade()
    {
        Assert.Equal(PlaceRefusal.CannotOpen, Destination(@"C:\Nothing").Refusal);
        Assert.Empty(_folders.WrittenRoots);
        Assert.Empty(_store.GetPlaces());
    }

    /// <summary>R-PLC-001.TC-4, second part (C7).</summary>
    [Fact]
    public void AMovedFolderIsTheSamePlaceAtItsNewPath()
    {
        Make(@"C:\Old");
        var place = Destination(@"C:\Old").Place!;
        _folders.Remove(@"C:\Old");
        Make(@"D:\New");
        _folders.Markers[@"D:\New"] = place.Id;

        Assert.Equal(place.Id, Destination(@"D:\New").Place!.Id);

        Assert.Equal(@"D:\New", _registry.Resolve(place.Id));
        Assert.Single(_store.GetPlaces());
    }

    /// <summary>R-PLC-001.TC-4, first part (C7): the copy would otherwise stand for the folder it was copied from.</summary>
    [Fact]
    public void ACopyOfAPlaceThatIsPresentIsRefused()
    {
        Make(@"C:\Letters", @"D:\Letters");
        var place = Destination(@"C:\Letters").Place!;
        _folders.Markers[@"D:\Letters"] = place.Id;

        Assert.Equal(PlaceRefusal.KnownElsewhere, Destination(@"D:\Letters").Refusal);
        Assert.Equal(@"C:\Letters", _registry.Resolve(place.Id));
    }

    [Fact]
    public void AnUnknownPlaceIsAway() => Assert.Null(_registry.Resolve(Guid.NewGuid()));

    private sealed class FakeLetters : IDriveLetters
    {
        /// <summary>The letters that lead to another computer, with the address if Windows can name it.</summary>
        public Dictionary<string, string?> Network { get; } = [];

        public bool IsNetwork(string letter) => Network.ContainsKey(letter);

        public string? NetworkAddress(string letter) => Network.GetValueOrDefault(letter);
    }
}
