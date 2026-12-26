using BackSync.Core;

namespace BackSync.Store.Tests;

internal static class Samples
{
    public static readonly DateTime Noon = new(2026, 12, 26, 12, 0, 0, 123, DateTimeKind.Utc);

    public static BaselineEntry Entry(string path, long size = 1) => new(path, false, size, Noon, size, Noon.AddSeconds(2));

    /// <summary>Saves a task with two places and one link, and returns it.</summary>
    public static SyncTask AddTask(IStore store)
    {
        var source = new Place(Guid.NewGuid(), "Documents", PlaceKind.Computer, @"C:\Users\Ann\Documents", Noon, HasMarker: false);
        var destination = new Place(Guid.NewGuid(), "NAS", PlaceKind.Network, @"\\nas\Ann");
        var task = new SyncTask(
            Guid.NewGuid(), "Papers", TaskPurpose.Checkpoint, TaskMode.OnRequest, RepeatEvery.Month, 90,
            ["*.tmp", "a \"b\", c"], true, source.Id, [new Link(Guid.NewGuid(), destination.Id, 14, Noon.AddDays(-30), true)]);
        store.SavePlace(source);
        store.SavePlace(destination);
        store.SaveTask(task);
        return task;
    }
}
