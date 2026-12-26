namespace BackSync.Core.Tests;

/// <summary>A store that keeps places only.</summary>
internal sealed class MemoryStore : IStore
{
    private readonly Dictionary<Guid, Place> _places = [];

    public IReadOnlyList<Place> GetPlaces() => [.. _places.Values];

    public void SavePlace(Place place) => _places[place.Id] = place;

    public IReadOnlyList<SyncTask> GetTasks() => throw new NotSupportedException();

    public void SaveTask(SyncTask task) => throw new NotSupportedException();

    public IReadOnlyList<BaselineEntry> GetBaseline(Guid linkId) => throw new NotSupportedException();

    public void SaveBaseline(Guid linkId, IEnumerable<BaselineEntry> entries) => throw new NotSupportedException();

    public void RemoveFromBaseline(Guid linkId, IEnumerable<string> paths) => throw new NotSupportedException();

    public void StartRun(Guid runId, Guid linkId, DateTime startedUtc) => throw new NotSupportedException();

    public void FinishRun(Guid runId, DateTime endedUtc, RunResult result) => throw new NotSupportedException();

    public StoredRun? GetLastRun(Guid linkId) => throw new NotSupportedException();

    public void Dispose()
    {
    }
}
