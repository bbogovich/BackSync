namespace BackSync.Core;

/// <summary>
/// What BackSync remembers between runs (A-STORE-1). When a method returns, what it wrote survives a power cut.
/// It may be called from any thread.
/// </summary>
public interface IStore : IDisposable
{
    IReadOnlyList<Place> GetPlaces();

    void SavePlace(Place place);

    /// <summary>Forgets a place that no task uses.</summary>
    void RemovePlace(Guid placeId);

    IReadOnlyList<Drive> GetDrives();

    void SaveDrive(Drive drive);

    /// <summary>
    /// Puts a new drive in the place of a known one, which is forgotten: all of it, or nothing when it fails. The
    /// links to its places start again without a baseline and history.
    /// </summary>
    void ReplaceDrive(Guid replacedId, Drive drive, DateTime nowUtc);

    /// <summary>The drives of which the user said that they are not the known one.</summary>
    IReadOnlyList<DriveEvidence> GetLeftAlone();

    void LeaveAlone(DriveEvidence evidence);

    IReadOnlyList<SyncTask> GetTasks();

    /// <summary>
    /// Adds the task or changes it. A link that it no longer has is forgotten, with its baseline and runs.
    /// The times of a link that is there already are left as they are. A link that now joins other folders starts again
    /// without a baseline and history, and is not matched, whatever the task says.
    /// </summary>
    void SaveTask(SyncTask task);

    /// <summary>Forgets the task, with its links and all that is known about them. Nothing on a drive is changed.</summary>
    void RemoveTask(Guid taskId);

    AppSettings GetSettings();

    /// <summary>Changes the settings in one step, so that two changes at once are both kept.</summary>
    void ChangeSettings(Func<AppSettings, AppSettings> change);

    IReadOnlyList<BaselineEntry> GetBaseline(Guid linkId);

    /// <summary>Adds or changes entries: all of them, or none when it fails.</summary>
    /// <param name="note">Written in the same step, so that the history never lacks a file that was changed.</param>
    void SaveBaseline(Guid linkId, IEnumerable<BaselineEntry> entries, HistoryNote? note = null);

    void RemoveFromBaseline(Guid linkId, IEnumerable<string> paths, HistoryNote? note = null);

    /// <summary>The files that runs have removed or replaced since then without a question, each path once (R-SAF-002.C3).</summary>
    IReadOnlyList<SidePath> GetRecentChanges(Guid linkId, DateTime sinceUtc);

    void AddRecentChange(Guid linkId, SidePath change, DateTime nowUtc);

    /// <summary>Starts the count again, because the user has been asked.</summary>
    void ForgetRecentChanges(Guid linkId);

    /// <summary>The files of a large change that wait for the user, also after a restart; none when nothing waits.</summary>
    IReadOnlyList<SidePath> GetWaiting(Guid linkId);

    /// <summary>Takes the place of all that waited before.</summary>
    void SetWaiting(Guid linkId, IEnumerable<SidePath> files);

    /// <summary>The questions about files that are not settled yet, the oldest first (R-SAF-001.C3).</summary>
    IReadOnlyList<OpenQuestion> GetQuestions();

    /// <summary>Takes the place of the question about the same path of the link, if there is one (M-QUE-1.I1).</summary>
    void SaveQuestion(OpenQuestion question, HistoryNote? note = null);

    void RemoveQuestion(Guid questionId);

    /// <summary>Remembers the answer. False when the question is not open any more, or asked again about other versions.</summary>
    bool AnswerQuestion(Guid questionId, FileAnswer answer);

    void StartRun(Guid runId, Guid linkId, DateTime startedUtc);

    /// <summary>Records the result, and the times of the link: the last run, and the last success if it was one.</summary>
    void FinishRun(Guid runId, DateTime endedUtc, RunResult result);

    /// <summary>Forgets a run that did nothing after all, so that the one before it is the last again.</summary>
    void RemoveRun(Guid runId);

    /// <summary>Remembers that the user was told now that the link is late.</summary>
    void SetReminded(Guid linkId, DateTime remindedUtc);

    /// <summary>The run of the link that was started last, also when the clock was set back since the one before.</summary>
    StoredRun? GetLastRun(Guid linkId);

    /// <summary>The last run of the link that reached its end, with or without files that it had to skip.</summary>
    StoredRun? GetLastFinishedRun(Guid linkId);
}

/// <summary>What was found when the store was opened.</summary>
public enum StoreState
{
    Ready,

    /// <summary>It was damaged. A copy was kept and an empty one started, so every link needs a first match.</summary>
    StartedAgain,

    /// <summary>A newer BackSync wrote it. It was not changed and cannot be used.</summary>
    TooNew,

    /// <summary>It could not be opened, for example because the disk is full. It was not replaced.</summary>
    Unavailable,
}

/// <summary>The result of opening the store. There is a store only when it can be used.</summary>
public sealed record StoreOpening(
    StoreState State, string Path, IStore? Store = null, string? DamagedCopy = null, Exception? Error = null);
