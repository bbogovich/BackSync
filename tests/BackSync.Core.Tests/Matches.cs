namespace BackSync.Core.Tests;

/// <summary>Where the first match of a link stands, for tests of two-way runs that are not about it.</summary>
internal static class Matches
{
    /// <summary>What the baseline of every link holds that has completed its first match.</summary>
    public static BaselineEntry Root { get; } = SyncPlanner.FolderEntry("");

    public static SyncMatch Done { get; } = new(true, "NAS", null, _ => { });

    /// <summary>Not done, and nobody was asked: enough while one of the two sides is empty.</summary>
    public static SyncMatch New { get; } = Done with { IsDone = false };
}
