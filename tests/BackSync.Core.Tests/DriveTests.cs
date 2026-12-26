namespace BackSync.Core.Tests;

/// <summary>R-PLC-002 with made-up drives.</summary>
public sealed class DriveTests : IDisposable
{
    private const string Differs = "other";

    private readonly MemoryPlaces _folders = new();
    private readonly MemoryStore _store = new();
    private readonly FakePartitions _partitions = new();
    private readonly NoLetters _letters = new();
    private readonly DriveRegistry _drives;
    private readonly PlaceRegistry _places;

    public DriveTests()
    {
        _drives = new DriveRegistry(_store, _partitions, _folders, _folders, TimeProvider.System);
        _places = new PlaceRegistry(_store, _folders, _folders, _letters, _drives, TimeProvider.System);
    }

    public void Dispose() => _store.Dispose();

    /// <summary>R-PLC-002.TC-1 (C2, C3, C4, C6): each row of the table; "none" stands for a serial number that is not reported.</summary>
    [Theory]
    [InlineData(true, true, "same", "recognised")]
    [InlineData(true, true, "differs", "recognised")]
    [InlineData(true, true, "none", "recognised")]
    [InlineData(false, true, "same", "recognised")]
    [InlineData(false, true, "differs", "ask")]
    [InlineData(false, true, "none", "ask")]
    [InlineData(false, false, "same", "ask")]
    [InlineData(true, false, "same", "ask")]
    [InlineData(true, false, "differs", "ask")]
    [InlineData(true, false, "none", "ask")]
    [InlineData(false, false, "differs", "unknown")]
    [InlineData(false, false, "none", "unknown")]
    public void EachRowOfTheTable(bool marker, bool partition, string hardware, string result)
    {
        var known = SetUp(@"E:\", "Home", "P1", "H1");
        var place = Destination(@"E:\Backup");
        if (!marker)
        {
            _folders.DriveMarkers.Clear();
        }

        _partitions.Connected[0] = _partitions.Connected[0] with
        {
            Serial = partition ? "P1" : Differs,
            HardwareSerial = hardware switch { "same" => "H1", "differs" => Differs, _ => null },
        };
        _folders.WrittenRoots.Clear();

        var folder = _places.Resolve(place.Id);
        var questions = _drives.Questions();

        Assert.Equal(result == "recognised" ? @"E:\Backup" : null, folder);
        Assert.Equal(result == "ask" ? 1 : 0, questions.Count);
        if (result == "ask")
        {
            var question = questions[0];
            Assert.Equal((DriveQuestionKind.Unsure, known.Id), (question.Kind, question.Drive.Id));
            Assert.Equal((marker, partition, hardware == "same"), (question.MarkerMatches, question.PartitionMatches, question.HardwareMatches));
        }

        // The marker is renewed when the drive is recognised without it, and nothing else is written (C3, C8).
        Assert.Equal(result == "recognised" && !marker ? [@"E:\"] : [], _folders.WrittenRoots);
        Assert.Equal(marker || result == "recognised", _folders.DriveMarkers.ContainsValue(known.Id));
    }

    /// <summary>A drive whose USB case never reported a serial number is known by its marker, and asked about without it.</summary>
    [Fact]
    public void ADriveWithoutAHardwareSerialNumberIsKnownByItsMarker()
    {
        SetUp(@"E:\", "Home", "P1", null);
        var place = Destination(@"E:\Backup");
        Assert.Equal(@"E:\Backup", _places.Resolve(place.Id));

        _folders.DriveMarkers.Clear();

        Assert.Null(_places.Resolve(place.Id));
        Assert.Single(_drives.Questions());
    }

    /// <summary>Some cases report the same number for every drive: it confirms nothing by itself, and the marker decides.</summary>
    [Fact]
    public void DrivesInCasesWithTheSameSerialNumberAreToldApart()
    {
        var first = SetUp(@"E:\", "One", "P1", "0001");
        _folders.DriveMarkers[@"F:\"] = Guid.NewGuid();
        Attach(@"F:\", "Two", "P2", "0001");

        var question = Assert.Single(_drives.Questions());
        Assert.True(question.IsElsewhere);
        Assert.False(_drives.Answer(question, DriveAnswer.Known, "x", false)); // the known drive is right there
        Assert.True(_drives.Answer(question, DriveAnswer.SomethingElse, "", false));
        Assert.Empty(_drives.Questions());

        var second = _drives.SetUp(_partitions.Connected[1], "Two")!;
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal((@"E:\", @"F:\"), (_drives.Find(first.Id), _drives.Find(second.Id)));
    }

    /// <summary>R-PLC-002.TC-2, first part (V1, C7).</summary>
    [Fact]
    public void ExchangedLettersAndEqualNamesChangeNothing()
    {
        var first = SetUp(@"E:\", "BACKUP", "P1", "H1");
        var second = SetUp(@"F:\", "BACKUP", "P2", null);
        Assert.NotEqual(first.Name, second.Name); // the user must be able to tell them apart

        AttachInOrder([(@"F:\", @"E:\"), (@"E:\", @"F:\")]);

        Assert.Equal((@"F:\", @"E:\"), (_drives.Find(first.Id), _drives.Find(second.Id)));
        Assert.Empty(_drives.Questions());
    }

    /// <summary>R-PLC-002.TC-2, second part (C5).</summary>
    [Fact]
    public void TwoDrivesWithOneMarkerAreBothLeftAlone()
    {
        var known = SetUp(@"E:\", "Home", "P1", "H1");
        var place = Destination(@"E:\Backup");
        _folders.DriveMarkers[@"F:\"] = known.Id;
        _ = _folders[@"F:\"];
        Attach(@"F:\", "Home", "P1", "H2");
        _folders.WrittenRoots.Clear();

        Assert.Null(_places.Resolve(place.Id));
        var question = Assert.Single(_drives.Questions());
        Assert.Equal((DriveQuestionKind.Twins, 2), (question.Kind, question.Partitions.Count));
        Assert.All(Enum.GetValues<DriveAnswer>(), a => Assert.False(_drives.Answer(question, a, "x", false)));
        Assert.Equal(PlaceRefusal.DriveUnsure, _places.Choose(@"F:\", TaskPurpose.Backup, PlaceSide.Destination).Refusal);
        Assert.Empty(_folders.WrittenRoots);

        _partitions.Connected.RemoveAt(1);
        Assert.Equal(@"E:\Backup", _places.Resolve(place.Id));
        Assert.Empty(_drives.Questions());
    }

    /// <summary>A copy that lost its marker must not get that of the drive it was copied from.</summary>
    [Fact]
    public void ACopyWithoutAMarkerIsNotTakenForTheDriveBesideIt()
    {
        var known = SetUp(@"E:\", "Home", "P1", "H1");
        Attach(@"F:\", "Home", "P1", "H1");

        Assert.Equal(@"E:\", _drives.Find(known.Id));
        Assert.True(Assert.Single(_drives.Questions()).IsElsewhere);
        Assert.Single(_folders.DriveMarkers);

        // Without the marker on either, there is no telling which is which.
        _folders.DriveMarkers.Clear();
        Assert.Null(_drives.Find(known.Id));
        Assert.Equal(2, _drives.Questions().Count);
        Assert.Empty(_folders.DriveMarkers);
    }

    public static TheoryData<int, int, int, bool> Orders()
    {
        var orders = new TheoryData<int, int, int, bool>();
        foreach (var reported in (bool[])[true, false])
        {
            orders.Add(0, 1, 2, reported);
            orders.Add(0, 2, 1, reported);
            orders.Add(1, 0, 2, reported);
            orders.Add(1, 2, 0, reported);
            orders.Add(2, 0, 1, reported);
            orders.Add(2, 1, 0, reported);
        }

        return orders;
    }

    /// <summary>
    /// R-PLC-002.TC-2, last part (C7): three known exFAT drives, letters in order of attachment, and one task for
    /// each. It is run with cases that report a hardware serial number, and with cases that do not.
    /// </summary>
    [Theory]
    [MemberData(nameof(Orders))]
    public void ThreeDrivesInEveryOrderOfAttachment(int first, int second, int third, bool reported)
    {
        string[] letters = [@"E:\", @"F:\", @"G:\"];
        var places = new List<Place>();
        for (var i = 0; i < 3; i++)
        {
            SetUp(letters[i], "BACKUP", $"P{i}", reported ? $"H{i}" : null);
            places.Add(Destination(letters[i] + "Backup"));
            _folders[$@"C:\Task {i}"]["a.txt"] = new($"of task {i}", DateTime.UnixEpoch);
        }

        AttachInOrder([.. new[] { first, second, third }.Select((drive, n) => (letters[drive], letters[n]))]);
        var engine = new SyncEngine(_folders, _folders, new FakeRoom());
        for (var i = 0; i < 3; i++)
        {
            var letter = letters[Array.IndexOf([first, second, third], i)];
            _folders.WrittenRoots.Clear();

            var folder = _places.Resolve(places[i].Id);
            Assert.Equal(letter + "Backup", folder);
            var result = engine.RunBackup(
                $@"C:\Task {i}", folder!, _store, Guid.NewGuid(), new SetAsideRule(Guid.NewGuid(), "t", DateTime.UnixEpoch, 30),
                null, null, null, CancellationToken.None);

            Assert.Equal((RunOutcome.Complete, 1), (result.Outcome, result.Copied));
            Assert.All(_folders.WrittenRoots, r => Assert.Equal(folder, r));
            Assert.Equal($"of task {i}", _folders[folder!]["a.txt"]!.Contents);
        }

        Assert.Empty(_drives.Questions());
    }

    /// <summary>R-PLC-002.TC-3, first part (C1).</summary>
    [Fact]
    public void ANewDriveIsMarkedAndItsPropertiesAreStored()
    {
        Attach(@"E:\", "BACKUP", "5A2C-91F4", "WX12", "WD Elements");
        _ = _folders[@"E:\Backup\Docs"];

        var place = Destination(@"E:\Backup\Docs");

        var drive = Assert.Single(_store.GetDrives());
        Assert.Equal(drive.Id, _folders.DriveMarkers[@"E:\"]);
        Assert.Equal(
            new Drive(drive.Id, "BACKUP", "BACKUP", "5A2C-91F4", "WX12", "WD Elements", "exFAT", 4_000_000_000_000, false, @"E:\"),
            drive);

        // M-PLC-1.I1: no letter in the place.
        Assert.Equal((PlaceKind.Drive, @"Backup\Docs", drive.Id, "Docs"), (place.Kind, place.Location, place.DriveId, place.Name));
    }

    [Fact]
    public void AWholeDriveCanBeAPlace()
    {
        SetUp(@"E:\", "Home", "P1", null);
        _ = _folders[@"E:\"];

        var place = Destination(@"E:\");

        Assert.Equal((PlaceKind.Drive, "", "Home"), (place.Kind, place.Location, place.Name));
        Assert.Equal(@"E:\", _places.Resolve(place.Id));
    }

    /// <summary>R-PLC-002.TC-3, second and third part (C8, C9), with and without a hardware serial number.</summary>
    [Theory]
    [InlineData("H2")]
    [InlineData(null)]
    public void NothingIsWrittenUntilTheUserSaysThatItIsTheKnownDrive(string? hardware)
    {
        var known = SetUp(@"E:\", "Home", "P1", "H1");
        var place = Destination(@"E:\Backup");
        _partitions.Connected[0] = _partitions.Connected[0] with { Name = "NEW", Serial = "P2", HardwareSerial = hardware };
        _folders.WrittenRoots.Clear();

        Assert.Null(_places.Resolve(place.Id));
        Assert.Equal(PlaceRefusal.DriveUnsure, _places.Choose(@"E:\Backup", TaskPurpose.Backup, PlaceSide.Destination).Refusal);
        Assert.Empty(_folders.WrittenRoots);
        Assert.Equal("P1", Assert.Single(_store.GetDrives()).PartitionSerial);

        Assert.True(_drives.Answer(Assert.Single(_drives.Questions()), DriveAnswer.Known, "Home drive", true));

        var drive = Assert.Single(_store.GetDrives());
        Assert.Equal(
            (known.Id, "Home drive", "NEW", "P2", hardware, true),
            (drive.Id, drive.Name, drive.PartitionName, drive.PartitionSerial, drive.HardwareSerial, drive.OffSite));
        Assert.Equal(@"E:\Backup", _places.Resolve(place.Id));
        Assert.Empty(_drives.Questions());
    }

    [Fact]
    public void TheAnswerWritesAMissingMarker()
    {
        var known = SetUp(@"E:\", "Home", "P1", null);
        _folders.DriveMarkers.Clear();

        Assert.True(_drives.Answer(Assert.Single(_drives.Questions()), DriveAnswer.Known, "Home", false));

        Assert.Equal(known.Id, _folders.DriveMarkers[@"E:\"]);
        Assert.Equal(@"E:\", _drives.Find(known.Id));
    }

    [Fact]
    public void AnAnswerForADriveThatIsGoneDoesNothing()
    {
        SetUp(@"E:\", "Home", "P1", "H1");
        _partitions.Connected[0] = _partitions.Connected[0] with { Serial = "P2" };
        var question = Assert.Single(_drives.Questions());
        _partitions.Connected[0] = _partitions.Connected[0] with { Serial = "P3" };

        Assert.False(_drives.Answer(question, DriveAnswer.Known, "Home", false));
        Assert.Equal("P1", Assert.Single(_store.GetDrives()).PartitionSerial);
    }

    [Fact]
    public void AnAnswerThatCannotBeWrittenLeavesTheQuestion()
    {
        SetUp(@"E:\", "Home", "P1", null);
        _folders.DriveMarkers.Clear();
        _folders.ReadOnly.Add(@"E:\");

        Assert.False(_drives.Answer(Assert.Single(_drives.Questions()), DriveAnswer.Known, "Home", false));
        Assert.Single(_drives.Questions());
    }

    /// <summary>UC-2: what was left alone is not asked about again, until something about it is different.</summary>
    [Fact]
    public void SomethingElseIsLeftAloneAndNotAskedAboutAgain()
    {
        SetUp(@"E:\", "Home", "P1", "H1");
        var place = Destination(@"E:\Backup");
        _partitions.Connected[0] = _partitions.Connected[0] with { Serial = "P2" };
        _folders.WrittenRoots.Clear();

        Assert.True(_drives.Answer(Assert.Single(_drives.Questions()), DriveAnswer.SomethingElse, "", false));

        Assert.Empty(_drives.Questions());
        Assert.Null(_places.Resolve(place.Id));
        Assert.Empty(_folders.WrittenRoots);

        _partitions.Connected[0] = _partitions.Connected[0] with { Serial = "P3" };
        Assert.Single(_drives.Questions());

        _partitions.Connected[0] = _partitions.Connected[0] with { Serial = "P1" };
        Assert.Equal(@"E:\Backup", _places.Resolve(place.Id));
    }

    /// <summary>The user may choose a folder on a drive that was left alone: it then becomes a drive of its own.</summary>
    [Fact]
    public void ADriveThatWasLeftAloneCanBeSetUp()
    {
        var known = SetUp(@"E:\", "Home", "P1", "H1");
        _partitions.Connected[0] = _partitions.Connected[0] with { Serial = "P2", HardwareSerial = "H2" };
        _drives.Answer(Assert.Single(_drives.Questions()), DriveAnswer.SomethingElse, "", false);
        _ = _folders[@"E:\Other"];

        var place = Destination(@"E:\Other");

        Assert.NotEqual(known.Id, place.DriveId);
        Assert.Equal(place.DriveId, _folders.DriveMarkers[@"E:\"]);
        Assert.Equal(2, _store.GetDrives().Count);
    }

    /// <summary>A marker that cannot be read now is no missing one: nothing is asked and nothing written.</summary>
    [Fact]
    public void ADriveWhoseMarkerCannotBeReadIsAway()
    {
        SetUp(@"E:\", "Home", "P1", "H1");
        var place = Destination(@"E:\Backup");
        _folders.Unreadable.Add(@"E:\");
        _folders.WrittenRoots.Clear();

        Assert.Null(_places.Resolve(place.Id));
        Assert.Empty(_drives.Questions());
        Assert.Equal(PlaceRefusal.CannotOpen, _places.Choose(@"E:\Backup", TaskPurpose.Backup, PlaceSide.Destination).Refusal);
        Assert.Empty(_folders.WrittenRoots);
    }

    /// <summary>The marker of another computer's BackSync, or of one that lost its data, is kept.</summary>
    [Fact]
    public void TheMarkerOfADriveThatIsNotKnownIsTakenOver()
    {
        var id = Guid.NewGuid();
        _folders.DriveMarkers[@"E:\"] = id;

        Assert.Equal(id, SetUp(@"E:\", "Home", "P1", null).Id);
    }

    /// <summary>A write-protected original needs the two serial numbers, because it cannot carry a marker.</summary>
    [Theory]
    [InlineData("H1", null)]
    [InlineData(null, PlaceRefusal.CannotWrite)]
    public void AnOriginalOnAWriteProtectedDriveNeedsBothSerialNumbers(string? hardware, PlaceRefusal? refusal)
    {
        Attach(@"E:\", "PHOTOS", "P1", hardware);
        _folders[@"E:\Photos"]["a.jpg"] = new("a", DateTime.UnixEpoch);
        _folders.ReadOnly.UnionWith([@"E:\", @"E:\Photos"]);

        var choice = _places.Choose(@"E:\Photos", TaskPurpose.Backup, PlaceSide.Source);

        Assert.Equal(refusal, choice.Refusal);
        Assert.Equal(refusal is null ? 1 : 0, _store.GetDrives().Count);
        if (choice.Place is { } place)
        {
            Assert.Equal(@"E:\Photos", _places.Resolve(place.Id));
        }
    }

    [Fact]
    public void ARefusedFolderDoesNotMakeItsDriveKnown()
    {
        Attach(@"E:\", "PHOTOS", "P1", "H1");
        _ = _folders[@"E:\Photos"];
        _folders.ReadOnly.Add(@"E:\Photos");

        Assert.Equal(PlaceRefusal.CannotWrite, _places.Choose(@"E:\Photos", TaskPurpose.Backup, PlaceSide.Destination).Refusal);
        Assert.Empty(_store.GetDrives());
        Assert.Empty(_folders.WrittenRoots);
    }

    /// <summary>M-PLC-1.I1: a place stored with a letter finds its drive again, whatever letter that has now.</summary>
    [Theory]
    [InlineData(@"E:\")]
    [InlineData(@"G:\")]
    public void APlaceStoredWithALetterIsGivenItsDrive(string letter)
    {
        var place = new Place(Guid.NewGuid(), "Backup", PlaceKind.Computer, @"E:\My\Backup");
        _store.SavePlace(place);
        Attach(letter, "BACKUP", "P1", null);
        Attach(letter == @"E:\" ? @"F:\" : @"E:\", "BACKUP", "P2", null);
        _ = _folders[letter + @"My\Backup"];
        _folders.Markers[letter + @"My\Backup"] = place.Id;

        Assert.Equal(letter + @"My\Backup", _places.Resolve(place.Id));

        var stored = Assert.Single(_store.GetPlaces());
        var drive = Assert.Single(_store.GetDrives());
        Assert.Equal((PlaceKind.Drive, @"My\Backup", drive.Id, place.Name), (stored.Kind, stored.Location, stored.DriveId, stored.Name));
        Assert.Equal((letter, "P1"), (drive.LastLetter, drive.PartitionSerial));
    }

    [Fact]
    public void APlaceStoredWithALetterStaysAwayWhenItsDriveIsNotCertain()
    {
        var place = new Place(Guid.NewGuid(), "Backup", PlaceKind.Computer, @"E:\Backup");
        _store.SavePlace(place);
        Attach(@"E:\", "A", "P1", null);
        Attach(@"F:\", "B", "P2", null);
        Assert.Null(_places.Resolve(place.Id)); // on neither

        foreach (var folder in (string[])[@"E:\Backup", @"F:\Backup"])
        {
            _ = _folders[folder];
            _folders.Markers[folder] = place.Id;
        }

        Assert.Null(_places.Resolve(place.Id)); // on both
        Assert.Equal(place, Assert.Single(_store.GetPlaces()));
        Assert.Empty(_store.GetDrives());
    }

    /// <summary>A folder of the computer that was deleted is not replaced by a copy on a drive.</summary>
    [Fact]
    public void APlaceOfTheComputerIsNotLookedForOnDrives()
    {
        _ = _folders[@"C:\"];
        _ = _folders[@"C:\Letters"];
        var place = Destination(@"C:\Letters");
        Attach(@"E:\", "A", "P1", null);
        _ = _folders[@"E:\Letters"];
        _folders.Markers[@"E:\Letters"] = place.Id;

        Assert.Equal(@"C:\Letters", _places.Resolve(place.Id));
        _folders.Remove(@"C:\Letters");
        Assert.Null(_places.Resolve(place.Id));
        Assert.Equal(PlaceKind.Computer, Assert.Single(_store.GetPlaces()).Kind);
    }

    /// <summary>A stored original without a marker was known by its path alone, which on a drive means nothing.</summary>
    [Fact]
    public void AStoredOriginalWithoutAMarkerIsAwayUntilItIsChosenAgain()
    {
        var place = new Place(Guid.NewGuid(), "Music", PlaceKind.Computer, @"E:\Music", HasMarker: false);
        _store.SavePlace(place);
        Attach(@"E:\", "A", "P1", "H1");
        _folders[@"E:\Music"]["a.mp3"] = new("a", DateTime.UnixEpoch);

        Assert.Null(_places.Resolve(place.Id));

        var chosen = _places.Choose(@"E:\Music", TaskPurpose.Backup, PlaceSide.Source).Place!;
        Assert.Equal((place.Id, PlaceKind.Drive, "Music"), (chosen.Id, chosen.Kind, chosen.Location));
        Assert.Single(_store.GetPlaces());
    }

    private Place Destination(string folder)
    {
        _ = _folders[folder];
        return _places.Choose(folder, TaskPurpose.Backup, PlaceSide.Destination).Place!;
    }

    private void Attach(string letter, string name, string serial, string? hardware, string? model = null) =>
        _partitions.Connected.Add(new Partition(letter, name, serial, hardware, model, "exFAT", 4_000_000_000_000));

    private Drive SetUp(string letter, string name, string serial, string? hardware)
    {
        Attach(letter, name, serial, hardware);
        return _drives.SetUp(_partitions.Connected[^1], name)!;
    }

    /// <summary>Unplugs every drive and connects them again: each pair is the letter before and the letter now.</summary>
    private void AttachInOrder((string Before, string Now)[] drives)
    {
        var before = _partitions.Connected.ToDictionary(p => p.Root);
        _partitions.Connected.Clear();
        foreach (var (letter, _) in drives)
        {
            _folders.MoveDrive(letter, "unplugged " + letter);
        }

        foreach (var (letter, now) in drives)
        {
            _folders.MoveDrive("unplugged " + letter, now);
            _partitions.Connected.Add(before[letter] with { Root = now });
        }
    }

    private sealed class NoLetters : IDriveLetters
    {
        public bool IsNetwork(string letter) => false;

        public string? NetworkAddress(string letter) => null;
    }
}
