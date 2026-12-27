namespace BackSync.Core.Tests;

/// <summary>What the setup of a task finds out about its folders before anything is written (R-UI-001).</summary>
public sealed class SetupLookTests
{
    private const string A = "laptop:";
    private const string B = "drive:";
    private static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    private readonly MemoryPlaces _places = new();
    private DriveRoom? _room;
    private string? _format;

    public SetupLookTests()
    {
        _places[A]["one"] = new("12345", Noon);
        _places[A]["two"] = new("123", Noon);
        _ = _places[B];
    }

    private SyncEngine Engine => new(_places, _places, new FakeRoom(() => _room, _ => _format), TimeProvider.System);

    /// <summary>R-UI-001.TC-1 (C2): only two folders that both contain files are compared, and nothing is written.</summary>
    [Fact]
    public void OnlyTwoFilledFoldersAreCompared()
    {
        Assert.Null(Engine.Compare(A, B, "NAS", null, default));

        _places[B]["one"] = new("54321", Noon.AddHours(1));
        _places[B]["three"] = new("3", Noon);
        var found = Engine.Compare(A, B, "NAS", null, default);

        Assert.Equal("one", Assert.Single(found!.Different).Path);
        Assert.Equal("two", Assert.Single(found.OnlyOnA).Path);
        Assert.Equal("three", Assert.Single(found.OnlyOnB).Path);
        Assert.Empty(_places.WrittenRoots);
    }

    [Fact]
    public void AFolderThatIsAwayIsNotTakenForAnEmptyOne()
    {
        _places.Remove(B);
        Assert.Throws<IOException>(() => Engine.Compare(A, B, "NAS", null, default));
    }

    /// <summary>R-UI-001.TC-2 (C4): what is missing is known before the start.</summary>
    [Fact]
    public void TheMissingRoomIsMeasured()
    {
        _room = new DriveRoom(6, 100); // one byte is kept free
        var backup = Engine.Measure(A, B, B, TaskPurpose.Backup, 30, default);

        Assert.Equal((2, 8L, 8L, 6L, 3L), (backup.Files, backup.Bytes, backup.Needed, backup.Free, backup.Missing));

        _places[B]["one"] = _places[A]["one"]; // is there already
        backup = Engine.Measure(A, B, B, TaskPurpose.Backup, 30, default);
        Assert.Equal((2, 8L, 3L, 0L), (backup.Files, backup.Bytes, backup.Needed, backup.Missing));
    }

    /// <summary>A folder that BackSync is going to make is empty, and has the room of the folder it will be in.</summary>
    [Fact]
    public void AFolderThatIsStillToBeMadeIsEmpty()
    {
        _room = new DriveRoom(1000, 1000);
        var backup = Engine.Measure(A, "drive:new", B, TaskPurpose.Backup, 30, default);
        Assert.Equal((8L, 1000L, 0L), (backup.Needed, backup.Free, backup.Missing));
    }

    /// <summary>Kept the same, the first folder gets files too.</summary>
    [Fact]
    public void BothFoldersKeptTheSameNeedRoom()
    {
        _room = new DriveRoom(10, 100);
        _places[B]["big"] = new("0123456789ABCDEF", Noon);
        var both = Engine.Measure(A, B, B, TaskPurpose.Same, 30, default);
        Assert.Equal((3, 8L, 0L, 7L), (both.Files, both.Needed, both.Missing, both.MissingInOriginal));
    }

    [Fact]
    public void FilesThatCannotBeCopiedAreFound()
    {
        _places.OnlineOnly[A] = ["one"];
        Assert.Equal(1, Engine.Measure(A, B, B, TaskPurpose.Backup, 30, default).OnlineOnly);
    }

    /// <summary>R-CPY-003.TC-3 (C2, C3): the drive cannot hold the largest file, which has a name.</summary>
    [Fact]
    public void TheLargestFileThatADriveCannotHoldIsFound()
    {
        _places[A]["film"] = new("film", Noon, 5L << 30);
        Assert.Null(Engine.Measure(A, B, B, TaskPurpose.Backup, 30, default).TooLarge);
        _format = "FAT32";
        Assert.Equal("film", Engine.Measure(A, B, B, TaskPurpose.Backup, 30, default).TooLarge?.Path);
    }
}
