namespace BackSync.Core;

/// <summary>Whether a place can be used now and, if not, what the user can do about it (SCR-PLACE-01.S1 to S4).</summary>
public enum PlaceState
{
    Present,

    /// <summary>It is not connected, does not answer, or is not what it was.</summary>
    Away,

    /// <summary>It is on a drive that BitLocker has locked (R-PLC-003.C5).</summary>
    Locked,

    /// <summary>The NAS did not accept the user name or password (R-PLC-003.C6).</summary>
    SignInNeeded,

    /// <summary>The security settings of Windows do not allow the connection to the NAS (R-PLC-003.C6).</summary>
    Blocked,

    /// <summary>Only the user can tell whether its drive is the known one (R-PLC-002).</summary>
    Unsure,

    /// <summary>Windows has let go of its drive, which can be unplugged (R-PLC-004.C3). It is away until it arrives again.</summary>
    Released,
}

/// <summary>A folder that cannot be used now.</summary>
/// <param name="Folder">What the user calls it.</param>
/// <param name="SinceUtc">When it was there last, or null when that is not known.</param>
public sealed record AwayFolder(string Folder, PlaceState State = PlaceState.Away, DateTime? SinceUtc = null);

/// <summary>Where a place is, or why it cannot be used.</summary>
/// <param name="Path">Only when it is present.</param>
/// <param name="LastSeenUtc">When it was there last.</param>
public sealed record PlaceFound(PlaceState State, string? Path = null, DateTime? LastSeenUtc = null);
