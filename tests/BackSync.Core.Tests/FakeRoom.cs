namespace BackSync.Core.Tests;

/// <summary>A drive with as much room as a test needs; by default it is not known, so nothing is checked.</summary>
internal sealed class FakeRoom(Func<DriveRoom?>? room = null) : IDriveRoom
{
    public DriveRoom? RoomOn(string folder) => room?.Invoke();
}
