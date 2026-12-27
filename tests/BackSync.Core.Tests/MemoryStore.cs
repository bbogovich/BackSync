namespace BackSync.Core.Tests;

/// <summary>A store that keeps places, and baselines in the way the real one does.</summary>
internal sealed class MemoryStore : IStore
{
    private readonly Dictionary<Guid, Place> _places = [];
    private readonly Dictionary<Guid, SortedDictionary<string, BaselineEntry>> _baselines = [];

    /// <summary>Called before each change to a baseline, a task or the settings, for tests that end a run there.</summary>
    public Action? BeforeWrite { get; set; }

    public IReadOnlyList<Place> GetPlaces() => [.. _places.Values];

    public void SavePlace(Place place) => _places[place.Id] = place;

    public void RemovePlace(Guid placeId) => _places.Remove(placeId);

    private readonly Dictionary<Guid, Drive> _drives = [];
    private readonly HashSet<DriveEvidence> _leftAlone = [];

    public IReadOnlyList<Drive> GetDrives() => [.. _drives.Values];

    public void SaveDrive(Drive drive) => _drives[drive.Id] = drive;

    public void ReplaceDrive(Guid replacedId, Drive drive, DateTime nowUtc) => throw new NotSupportedException();

    public IReadOnlyList<DriveEvidence> GetLeftAlone() => [.. _leftAlone];

    public void LeaveAlone(DriveEvidence evidence) => _leftAlone.Add(evidence);

    private readonly List<SyncTask> _tasks = [];

    public IReadOnlyList<SyncTask> GetTasks() => _tasks;

    public void SaveTask(SyncTask task)
    {
        BeforeWrite?.Invoke();
        _tasks.RemoveAll(t => t.Id == task.Id);
        _tasks.Add(task);
    }

    public void RemoveTask(Guid taskId)
    {
        BeforeWrite?.Invoke();
        _tasks.RemoveAll(t => t.Id == taskId);
    }

    private AppSettings _settings = new();

    public AppSettings GetSettings() => _settings;

    public void ChangeSettings(Func<AppSettings, AppSettings> change)
    {
        BeforeWrite?.Invoke();
        _settings = change(_settings);
    }

    public IReadOnlyList<BaselineEntry> GetBaseline(Guid linkId) => [.. Of(linkId).Values];

    public void SaveBaseline(Guid linkId, IEnumerable<BaselineEntry> entries, HistoryNote? note = null)
    {
        BeforeWrite?.Invoke();
        Add(note);
        foreach (var entry in entries)
        {
            Of(linkId)[entry.Path] = entry;
        }
    }

    public void RemoveFromBaseline(Guid linkId, IEnumerable<string> paths, HistoryNote? note = null)
    {
        BeforeWrite?.Invoke();
        Add(note);
        foreach (var path in paths)
        {
            Of(linkId).Remove(path);
        }
    }

    private readonly Dictionary<(Guid, Side, string), DateTime> _recent = [];
    private readonly Dictionary<Guid, List<SidePath>> _waiting = [];

    public IReadOnlyList<SidePath> GetRecentChanges(Guid linkId, DateTime sinceUtc) =>
        [.. _recent.Where(r => r.Key.Item1 == linkId && r.Value >= sinceUtc).Select(r => new SidePath(r.Key.Item2, r.Key.Item3))];

    public void AddRecentChange(Guid linkId, SidePath change, DateTime nowUtc) => _recent[(linkId, change.Arose, change.Path)] = nowUtc;

    public void ForgetRecentChanges(Guid linkId)
    {
        foreach (var key in _recent.Keys.Where(k => k.Item1 == linkId).ToList())
        {
            _recent.Remove(key);
        }
    }

    public IReadOnlyList<SidePath> GetWaiting(Guid linkId) => _waiting.GetValueOrDefault(linkId, []);

    public void SetWaiting(Guid linkId, IEnumerable<SidePath> files) => _waiting[linkId] = [.. files];

    private readonly List<OpenQuestion> _questions = [];

    public IReadOnlyList<OpenQuestion> GetQuestions() => [.. _questions];

    /// <summary>The files noted for the history, in their order.</summary>
    public List<HistoryItem> Notes { get; } = [];

    private void Add(HistoryNote? note)
    {
        if (note is not null)
        {
            Notes.Add(note.Item);
        }
    }

    public void SaveQuestion(OpenQuestion question, HistoryNote? note = null)
    {
        Add(note);
        _questions.RemoveAll(q => q.LinkId == question.LinkId && PathNames.Comparer.Equals(q.Asked.Path, question.Asked.Path));
        _questions.Add(question);
    }

    public void RemoveQuestion(Guid questionId) => _questions.RemoveAll(q => q.Id == questionId);

    public bool AnswerQuestion(Guid questionId, FileAnswer answer)
    {
        var at = _questions.FindIndex(q => q.Id == questionId);
        if (at >= 0)
        {
            _questions[at] = _questions[at] with { Answer = answer };
        }

        return at >= 0;
    }

    /// <summary>All runs, in the order in which they began.</summary>
    public List<StoredRun> Runs { get; } = [];

    public void StartRun(Guid runId, Guid linkId, DateTime startedUtc) =>
        Runs.Add(new StoredRun(runId, linkId, startedUtc, null, RunOutcome.Stopped, 0, 0));

    public void FinishRun(Guid runId, DateTime endedUtc, RunResult result)
    {
        var at = Runs.FindIndex(r => r.Id == runId);
        Runs[at] = Runs[at] with
        {
            EndedUtc = endedUtc, Outcome = result.Outcome, Copied = result.Copied, Replaced = result.Replaced, Skipped = result.Skipped.Count,
        };
        if (result.Outcome == RunOutcome.Complete && _tasks.FindIndex(t => t.Links.Any(l => l.Id == Runs[at].LinkId)) is >= 0 and var of)
        {
            _tasks[of] = _tasks[of] with
            {
                Links = [.. _tasks[of].Links.Select(l => l.Id == Runs[at].LinkId ? l with { LastSuccessUtc = endedUtc } : l)],
            };
        }
    }

    public void SetReminded(Guid linkId, DateTime remindedUtc) => throw new NotSupportedException();

    public StoredRun? GetLastRun(Guid linkId) => Runs.LastOrDefault(r => r.LinkId == linkId);

    public StoredRun? GetLastFinishedRun(Guid linkId) =>
        Runs.LastOrDefault(r => r.LinkId == linkId && r.Outcome is RunOutcome.Complete or RunOutcome.CompleteWithSkips);

    public void RemoveRun(Guid runId) => Runs.RemoveAll(r => r.Id == runId);

    public void Dispose()
    {
    }

    private SortedDictionary<string, BaselineEntry> Of(Guid linkId)
    {
        if (!_baselines.TryGetValue(linkId, out var baseline))
        {
            _baselines[linkId] = baseline = new(PathNames.Comparer);
        }

        return baseline;
    }
}
