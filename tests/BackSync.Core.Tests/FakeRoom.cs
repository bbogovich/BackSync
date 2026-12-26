namespace BackSync.Core.Tests;

/// <summary>A drive with as much room as a test needs; by default it is not known, so nothing is checked.</summary>
internal sealed class FakeRoom(Func<DriveRoom?>? room = null, Func<string, string?>? format = null) : IDriveRoom
{
    public DriveRoom? RoomOn(string folder) => room?.Invoke();

    public string? FormatOf(string folder) => format?.Invoke(folder);
}
