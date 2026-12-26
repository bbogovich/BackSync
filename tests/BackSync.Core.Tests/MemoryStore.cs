namespace BackSync.Core.Tests;

/// <summary>A store that keeps places, and baselines in the way the real one does.</summary>
internal sealed class MemoryStore : IStore
{
    private readonly Dictionary<Guid, Place> _places = [];
    private readonly Dictionary<Guid, SortedDictionary<string, BaselineEntry>> _baselines = [];

    /// <summary>Called before each change to a baseline, for tests that end a run there.</summary>
    public Action? BeforeWrite { get; set; }

    public IReadOnlyList<Place> GetPlaces() => [.. _places.Values];

    public void SavePlace(Place place) => _places[place.Id] = place;

    private readonly Dictionary<Guid, Drive> _drives = [];
    private readonly HashSet<DriveEvidence> _leftAlone = [];

    public IReadOnlyList<Drive> GetDrives() => [.. _drives.Values];

    public void SaveDrive(Drive drive) => _drives[drive.Id] = drive;

    public void ReplaceDrive(Guid replacedId, Drive drive, DateTime nowUtc) => throw new NotSupportedException();

    public IReadOnlyList<DriveEvidence> GetLeftAlone() => [.. _leftAlone];

    public void LeaveAlone(DriveEvidence evidence) => _leftAlone.Add(evidence);

    private readonly List<SyncTask> _tasks = [];

    public IReadOnlyList<SyncTask> GetTasks() => _tasks;

    public void SaveTask(SyncTask task) => _tasks.Add(task);

    public IReadOnlyList<BaselineEntry> GetBaseline(Guid linkId) => [.. Of(linkId).Values];

    public void SaveBaseline(Guid linkId, IEnumerable<BaselineEntry> entries)
    {
        BeforeWrite?.Invoke();
        foreach (var entry in entries)
        {
            Of(linkId)[entry.Path] = entry;
        }
    }

    public void RemoveFromBaseline(Guid linkId, IEnumerable<string> paths)
    {
        BeforeWrite?.Invoke();
        foreach (var path in paths)
        {
            Of(linkId).Remove(path);
        }
    }

    public void StartRun(Guid runId, Guid linkId, DateTime startedUtc) => throw new NotSupportedException();

    public void FinishRun(Guid runId, DateTime endedUtc, RunResult result) => throw new NotSupportedException();

    public void SetReminded(Guid linkId, DateTime remindedUtc) => throw new NotSupportedException();

    public StoredRun? GetLastRun(Guid linkId) => throw new NotSupportedException();

    public void Dispose()
    {
    }

    private SortedDictionary<string, BaselineEntry> Of(Guid linkId)
    {
        if (!_baselines.TryGetValue(linkId, out var baseline))
        {
            _baselines[linkId] = baseline = new(StringComparer.OrdinalIgnoreCase);
        }

        return baseline;
    }
}
