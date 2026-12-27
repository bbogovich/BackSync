using System.Collections.Concurrent;

namespace BackSync.Core;

/// <summary>What came of the run to one destination: a result, or the error that ended it.</summary>
/// <param name="Folder">What to call the destination, as <see cref="PlaceRegistry.Describe"/> does.</param>
public sealed record DestinationRun(Guid LinkId, string Folder, RunResult? Result, Exception? Error = null);

/// <summary>What the status of one destination is worked out from.</summary>
/// <param name="Folder">What to call the destination, as <see cref="PlaceRegistry.Describe"/> does.</param>
public sealed record DestinationFacts(Guid LinkId, string Folder, LinkFacts Facts)
{
    /// <summary>Whether the last run is held for a large change, rather than because it is the first (R-SAF-002).</summary>
    public bool IsLargeHeld { get; init; }

    /// <summary>What is held; null after a restart, until BackSync has looked again.</summary>
    public LargeChange? Large { get; init; }
}

/// <summary>
/// A task of the store with its runs and results. It can have several destinations, each with its own link (R-BAK-002).
/// </summary>
public sealed partial class StoredTask
{
    private readonly IStore _store;
    private readonly PlaceRegistry _places;
    private readonly FolderPairs _pairs;
    private readonly DriveWork _work;
    private readonly SetAsideStore _setAside;
    private readonly Lock _expiring = new();
    private readonly SyncEngine _engine;
    private readonly TimeProvider _time;
    private readonly Scheduler _scheduler;
    private readonly ChangeFinder? _finder;
    private readonly Lock _recording = new();

    // Held while the task is read and saved again, so that no link is lost.
    private readonly Lock _changing = new();

    // By link, and only until a restart.
    private readonly ConcurrentDictionary<Guid, HeldChanges> _agreed = [];
    private readonly ConcurrentDictionary<Guid, MatchAnswer> _answers = [];
    private readonly ConcurrentDictionary<Guid, IReadOnlyList<LargeChange>> _agreedLarge = [];
    private readonly ConcurrentDictionary<Guid, IReadOnlyList<LargeChange>> _large = []; // what is held, for the user to see
    private readonly Dictionary<Guid, DateTime> _lastExpiredUtc = []; // by place, guarded by _expiring

    // Guarded by _recording, with what is written about a run.
    private readonly Dictionary<Guid, DateTime> _remindedUtc = [];
    private Guid? _runningLink;
    private StoredRun? _runBefore;

    /// <param name="scheduler">Shared by all tasks: it decides when each of their links may run.</param>
    /// <param name="finder">Told of every run, so that it watches the folders and knows when the next one is needed.</param>
    /// <param name="checkpoints">Those on the drives, unless a test says otherwise.</param>
    /// <param name="history">Where it is written what the runs do and what the user answers.</param>
    public StoredTask(
        IStore store, PlaceRegistry places, DriveWork work, SetAsideStore setAside, SyncEngine engine, TimeProvider time,
        Scheduler scheduler, Guid id, ChangeFinder? finder = null, ICheckpoints? checkpoints = null, HistoryLog? history = null)
    {
        _checkpoints = checkpoints ?? new CheckpointStore();
        _store = store;
        _history = history;
        _places = places;
        _pairs = new FolderPairs(store, places);
        _work = work;
        _setAside = setAside;
        _engine = engine;
        _time = time;
        _scheduler = scheduler;
        _finder = finder;
        Id = id;
        OriginalFolder = places.Describe(store.GetPlaces().First(p => p.Id == Task.SourceId));
        MarkFolders();
    }

    public Guid Id { get; }

    /// <summary>The task as it is stored now.</summary>
    public SyncTask Task => _store.GetTasks().First(t => t.Id == Id);

    public string OriginalFolder { get; }

    /// <summary>
    /// What the status of each destination is worked out from (A-HLT-1.K1): what is stored, never what was shown. The
    /// run that is going on is left out, because until its end it is stored as stopped.
    /// </summary>
    /// <param name="look">
    /// Whether to look for the folders now, which can take long when one is on a network. Otherwise they are
    /// where the last look or run found them.
    /// </param>
    public IReadOnlyList<DestinationFacts> Facts(bool look)
    {
        var task = Task;
        var original = Find(task.SourceId);
        var found = task.Links.ToDictionary(l => l.Id, l => Find(l.DestinationId));
        if (look)
        {
            foreach (var link in task.Links)
            {
                LookAtLarge(task, link, original?.Path, found[link.Id]?.Path);
            }
        }

        lock (_recording)
        {
            task = Task; // a run may have ended during the look
            return
            [
                .. task.Links.Select(link =>
                {
                    var folder = NameOf(link);
                    return FactsOf(task, link, folder, FindAway(original, folder, found.GetValueOrDefault(link.Id)));
                }),
            ];
        }

        PlaceFound? Find(Guid place) => look ? _places.Look(place) : _places.Last(place);
    }

    /// <summary>Remembers that the user was told now that this backup is late, also when it cannot be stored.</summary>
    public void Reminded(Guid linkId)
    {
        lock (_recording)
        {
            _remindedUtc[linkId] = Now;
            _store.SetReminded(linkId, Now);
        }
    }

    /// <summary>
    /// The largest file of the original when the drive of the folder cannot hold it, for the setup to name it; null when
    /// everything fits (R-CPY-003.C2, C3). While the original is away nothing is known of its files.
    /// </summary>
    public FileEntry? TooLargeFor(string folder, CancellationToken cancellationToken = default) =>
        _places.Look(Task.SourceId).Path is { } original
            ? _engine.TooLargeFor(original, folder, cancellationToken)
            : null;

    /// <summary>
    /// Adds a destination, which gets everything with its first run. The others stay as they are (R-BAK-002.C4).
    /// Returns why the folder cannot be one, or null.
    /// </summary>
    /// <param name="drive">What the user said about its drive, when that was not known.</param>
    public FolderRefusal? AddDestination(string folder, NewDrive? drive = null)
    {
        using var job = _work.Begin(folder);
        if (job is null)
        {
            return new FolderRefusal(PlaceRefusal.CannotOpen);
        }

        // Before the folder gets its marker: nothing is written to a drive that is not taken.
        if (_pairs.Check(Task, folder) is { } refusal)
        {
            return refusal;
        }

        if (TooLargeFor(folder) is not null)
        {
            return new FolderRefusal(PlaceRefusal.FileTooLarge);
        }

        var choice = _places.Choose(folder, Task.Purpose, PlaceSide.Destination, drive);
        if (choice.Place is not { } place)
        {
            return choice.Refusal is { } reason ? new FolderRefusal(reason) : null;
        }

        lock (_changing)
        {
            var task = Task;
            if (task.SourceId == place.Id || task.Links.Any(l => l.DestinationId == place.Id))
            {
                return new FolderRefusal(PlaceRefusal.AlreadyUsed);
            }

            _store.SaveTask(task with { Links = [.. task.Links, NewLink(place)] });
        }

        _finder?.Read();
        return null;
    }

    /// <summary>
    /// Changes the name, when it runs, whether it is paused, for how long files are kept or a reminder time. The folders
    /// and what is known about them stay as they are.
    /// </summary>
    public void Change(Func<SyncTask, SyncTask> change)
    {
        lock (_changing)
        {
            var now = Task;
            var changed = change(now);
            _store.SaveTask(now with
            {
                Name = changed.Name,
                Mode = changed.Mode,
                Repeat = changed.Repeat,
                Paused = changed.Paused,
                KeepDays = changed.KeepDays,
                Links = [.. now.Links.Select(l => l with
                {
                    RemindDays = changed.Links.FirstOrDefault(c => c.Id == l.Id)?.RemindDays ?? l.RemindDays,
                })],
            });
        }

        _finder?.Read();
        _scheduler.Look(); // a checkpoint may be due now
    }

    /// <summary>
    /// Forgets the task once no run of it is in progress. The files on both sides stay as they are, with the markers of
    /// the folders and what is set aside (SCR-TASK-01.S3).
    /// </summary>
    public void Remove(CancellationToken cancellationToken)
    {
        // A link that no task has waits for the runs of this task only, not for those of others with the same folders.
        var link = Guid.NewGuid();
        using var request = _scheduler.Ask(Id, [link]);
        using var turn = request.Take(link, cancellationToken);
        lock (_changing)
        {
            _store.RemoveTask(Id);
        }

        _finder?.Read();
    }

    /// <summary>
    /// Runs the backup to one destination after the other, and records each run for itself: one that is away or fails
    /// does not hold up the others (R-BAK-002.C2). Only what the user stops is not started for the rest.
    /// </summary>
    /// <param name="ended">Told of each destination when it is done.</param>
    /// <param name="turn">
    /// Leave to run one link that is due by itself: only that one is run. Without it the user asked, and all are.
    /// </param>
    public IReadOnlyList<DestinationRun> Run(
        IProgress<RunProgress>? progress, CancellationToken cancellationToken, Action<DestinationRun>? ended = null,
        Turn? turn = null)
    {
        var runs = new List<DestinationRun>();
        MarkFolders();
        PlaceFound? original = null;
        IReadOnlyList<Guid> links = turn is null ? [.. Task.Links.Select(l => l.Id)] : [turn.LinkId];
        using var request = turn is null ? _scheduler.Ask(Id, links) : null;
        foreach (var id in links)
        {
            // Read again, because a drive may have been replaced: its link then starts without history.
            var task = Task;
            if (task.Links.FirstOrDefault(l => l.Id == id) is not { } link)
            {
                continue;
            }

            var folder = NameOf(link);
            DestinationRun run;
            var now = turn;
            try
            {
                now ??= request!.Take(id, cancellationToken);
                DeleteExpired(link.DestinationId);

                // It can go away between two runs. One that is away is not looked for again, which can take long.
                original = original is { Path: null } ? original : _places.Look(task.SourceId);
                run = new DestinationRun(id, folder, RunTo(task, link, folder, original, now, progress, cancellationToken));
            }
            catch (OperationCanceledException) when (now is null)
            {
                run = new DestinationRun(id, folder, new RunResult(RunOutcome.Stopped, 0, 0, []));
            }
            catch (Exception e)
            {
                run = new DestinationRun(id, folder, null, e);
            }
            finally
            {
                now?.Dispose();
            }

            End(run);
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }

        return runs;

        void End(DestinationRun run)
        {
            runs.Add(run);
            _finder?.Ended(run.LinkId, run.Result);
            if (turn is { IsRetry: true } && run.Result?.Outcome == RunOutcome.NotStarted)
            {
                _scheduler.TryAgain(run.LinkId); // the place was away before anybody noticed, so it is still owed
            }

            ended?.Invoke(run);
        }
    }

    /// <summary>
    /// If BackSync is cut off, the run is remembered as stopped. While one of the places is away no run is started
    /// (R-PLC-001.V1), nor on a drive that Windows lets go or has let go (R-PLC-004.C5).
    /// </summary>
    private RunResult RunTo(
        SyncTask task, Link link, string folder, PlaceFound foundOriginal, Turn turn, IProgress<RunProgress>? progress,
        CancellationToken cancellationToken)
    {
        var foundBackup = _places.Look(link.DestinationId);
        if (foundOriginal.Path is not { } original || foundBackup.Path is not { } backup)
        {
            return NotStarted(FindAway(foundOriginal, folder, foundBackup));
        }

        using var job = _work.Begin(original, backup);
        if (job is null)
        {
            return NotStarted(Refused());
        }

        var runId = Guid.NewGuid();
        var started = Now;
        lock (_recording)
        {
            _runBefore = _store.GetLastRun(link.Id);
            _store.StartRun(runId, link.Id, started);
            _runningLink = link.Id;
        }

        RunResult result;
        var notes = Begin(HistoryKind.Run, task, link);
        var isNoted = false;
        using var heartbeat = progress is null ? null : new Heartbeat(progress, _time);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now);
        _places.Changed += StopWhenAway;
        try
        {
            _finder?.Begun(link.Id);
            var rule = RuleOf(task, started);
            var agreed = _agreedLarge.GetValueOrDefault(link.Id);
            result = task.Purpose switch
            {
                TaskPurpose.Same => _engine.RunSync(
                    original, backup, _store, link.Id, rule, MatchOf(link, SetMatched), agreed,
                    heartbeat, stop.Token, job.NoNewFile, turn.PutsOff, notes),
                TaskPurpose.Checkpoint => _engine.RunCheckpoint(
                    original, backup, _checkpoints, task.Id, task.Name, heartbeat, turn.PutsOff, stop.Token, job.NoNewFile),
                _ => _engine.RunBackup(
                    original, backup, _store, link.Id, rule, FirstOf(link, SetMatched), agreed,
                    heartbeat, stop.Token, job.NoNewFile, turn.PutsOff, notes),
            };
            result = Remember(link.Id, result);
            if (result.Outcome == RunOutcome.NotStarted)
            {
                _store.RemoveRun(runId); // it waits for mains power, and what the last one did still counts
                notes.Forget();
            }
            else
            {
                _store.FinishRun(runId, Now, result);
                notes.End(result);
            }

            isNoted = true;
        }
        finally
        {
            _places.Changed -= StopWhenAway;
            if (!isNoted)
            {
                notes.Cut();
            }

            lock (_recording)
            {
                _runningLink = null;
            }
        }

        if (result.Outcome == RunOutcome.Stopped && !cancellationToken.IsCancellationRequested)
        {
            return result with
            {
                Away = job.NoNewFile.IsCancellationRequested ? Refused()
                    : FindAway(_places.Look(task.SourceId), folder, _places.Look(link.DestinationId)),
            };
        }

        return result.MissingBytes > 0 && task.Purpose != TaskPurpose.Checkpoint ? result with { Offer = OldestFor(backup, result.MissingBytes) } : result;

        // The drive is still there, but BackSync leaves it alone.
        AwayFolder[] Refused() => FindAway(
            _work.Refuses(original) ? foundOriginal with { State = PlaceState.Away } : foundOriginal,
            folder,
            _work.Refuses(backup) ? foundBackup with { State = PlaceState.Away } : foundBackup);

        // The run would find out by itself, but on a network only after a long time (R-PLC-003.C8).
        void StopWhenAway(Guid place)
        {
            if ((place == task.SourceId || place == link.DestinationId) && _places.Last(place)?.State != PlaceState.Present)
            {
                try
                {
                    stop.Cancel();
                }
                catch (ObjectDisposedException)
                {
                    // The run has just ended.
                }
            }
        }

        // The other links are saved as they are now: one may have been added since the run started.
        void SetMatched(bool isMatched)
        {
            lock (_changing)
            {
                var now = Task;
                _store.SaveTask(now with { Links = [.. now.Links.Select(l => l.Id == link.Id ? l with { Matched = isMatched } : l)] });
            }

            if (isMatched)
            {
                _agreed.TryRemove(link.Id, out _);
                _answers.TryRemove(link.Id, out _);
            }
        }
    }

    /// <summary>
    /// Remembers what the user has chosen for the files that differ, when two folders are kept the same for the first
    /// time (R-SYN-002). It counts until a run has matched the folders; after a restart BackSync asks again.
    /// </summary>
    public void Answer(Guid linkId, MatchAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        _answers[linkId] = answer;
        Note(HistoryKind.MatchAnswer, linkId, answer.Shown.Different.Count, answer.Choice.ToString());
    }

    /// <summary>
    /// Remembers that the user agrees to what a held run of this destination asked about. It counts for its next runs,
    /// until one of them has matched the folders; after a restart BackSync asks again.
    /// </summary>
    public void Agree(Guid linkId, HeldChanges changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        _agreed[linkId] = changes;
        Note(HistoryKind.Agreed, linkId, changes.Count);
    }

    /// <summary>
    /// The same for a large change (R-SAF-002.C6). It counts for this destination alone, until a run has reached its end
    /// or asks again.
    /// </summary>
    public void Agree(Guid linkId, LargeChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        _agreedLarge.AddOrUpdate(linkId, [change], (_, before) => [.. before.Where(a => a.Arose != change.Arose), change]);
        Note(HistoryKind.Agreed, linkId, change.Files.Count);
    }

    /// <summary>Copies the files of a large change back to the side where they are gone or changed (R-SAF-002.C7).</summary>
    /// <remarks>What could not be put back goes on waiting: the next run is held for it.</remarks>
    public RunResult PutBack(Guid linkId, LargeChange change, CancellationToken cancellationToken)
    {
        _agreedLarge.AddOrUpdate(linkId, [], (_, before) => [.. before.Where(a => a.Arose != change.Arose)]);
        var task = Task;
        if (task.Links.FirstOrDefault(l => l.Id == linkId) is not { } link)
        {
            return NotStarted([]);
        }

        var (foundOriginal, foundBackup) = (_places.Look(task.SourceId), _places.Look(link.DestinationId));
        if (foundOriginal.Path is not { } original || foundBackup.Path is not { } backup)
        {
            return NotStarted(FindAway(foundOriginal, NameOf(link), foundBackup));
        }

        using var job = _work.Begin(original, backup);
        if (job is null)
        {
            return NotStarted([]);
        }

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now);
        using var request = _scheduler.Ask(Id, [linkId]);
        Turn turn;
        try
        {
            turn = request.Take(linkId, stop.Token);
        }
        catch (OperationCanceledException)
        {
            return new RunResult(RunOutcome.Stopped, 0, 0, []);
        }

        using (turn)
        {
            return PutBack(task, link, change, notes => _engine.PutBack(
                original, backup, _store, linkId, new SetAsideRule(task.Id, task.Name, Now, task.KeepDays), change, notes, stop.Token,
                job.NoNewFile));
        }
    }

    /// <summary>
    /// What a run found out about large changes: the questions that wait now, and which answers have been used. When both
    /// sides have a large change, the answer to one of them is kept until the other has one too.
    /// </summary>
    private RunResult Remember(Guid linkId, RunResult result)
    {
        if (result.Outcome is not (RunOutcome.Complete or RunOutcome.CompleteWithSkips or RunOutcome.Held))
        {
            return result;
        }

        _agreedLarge.AddOrUpdate(linkId, [], (_, before) => [.. before.Where(a => result.Large.Any(l => IsAnswer(a, l)))]);
        _large[linkId] = result.Large;
        return result with { Large = Unanswered(linkId) };
    }

    private IReadOnlyList<LargeChange> Unanswered(Guid linkId)
    {
        var agreed = _agreedLarge.GetValueOrDefault(linkId) ?? [];
        return [.. (_large.GetValueOrDefault(linkId) ?? []).Where(l => !agreed.Any(a => IsAnswer(a, l)))];
    }

    private static bool IsAnswer(LargeChange agreed, LargeChange change) =>
        agreed.Arose == change.Arose && change.IsCoveredBy(agreed);

    /// <summary>
    /// Looks whether the large change for which the last run is held is still there, and withdraws the question when it is
    /// not (R-SAF-002.C8). What cannot be read now changes nothing.
    /// </summary>
    private void LookAtLarge(SyncTask task, Link link, string? original, string? backup)
    {
        StoredRun? held;
        lock (_recording)
        {
            held = _store.GetLastRun(link.Id);
            if (!link.Matched || held?.Outcome != RunOutcome.Held || _runningLink is not null || original is null || backup is null)
            {
                return;
            }
        }

        using var job = _work.Begin(original, backup);
        if (job is null)
        {
            return;
        }

        LargeChangeLook? seen;
        try
        {
            seen = task.Purpose == TaskPurpose.Same
                ? _engine.LookAtSync(original, backup, _store, link.Id, job.NoNewFile)
                : _engine.LookAtBackup(original, backup, _store, link.Id, job.NoNewFile);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            return;
        }

        lock (_recording)
        {
            // A run that has started meanwhile knows better.
            if (seen is not null && _store.GetLastRun(link.Id)?.Id == held.Id)
            {
                _store.SetWaiting(link.Id, seen.Waiting);
                _large[link.Id] = seen.Large;
            }
        }
    }

    /// <summary>
    /// Deletes the files set aside whose days are over (R-CPY-002.C3). It may be called at any time: it does so once
    /// a day for each folder, and only while that is present. The original has some too when two folders are kept the same, and after "Put them
    /// back". A task that never ran deletes nothing: what is there is of another one, perhaps on another computer
    /// (R-DAT-001.C6).
    /// </summary>
    public void DeleteExpired()
    {
        var task = Task;
        var links = task.Links.Where(l => l.Matched || l.LastRunUtc is not null).ToList();
        foreach (var place in links.Select(l => l.DestinationId).Concat(links.Count > 0 ? [task.SourceId] : []))
        {
            DeleteExpired(place);
        }
    }

    private void DeleteExpired(Guid place)
    {
        lock (_expiring)
        {
            var now = Now;
            if ((_lastExpiredUtc.TryGetValue(place, out var last) && now - last < TimeSpan.FromDays(1))
                || _places.Resolve(place) is not { } folder)
            {
                return;
            }

            using var job = _work.Begin(folder);
            if (job is null)
            {
                return;
            }

            var days = _store.GetTasks().ToDictionary(t => t.Id, t => t.KeepDays);
            try
            {
                _setAside.Expire(folder, now, id => days.TryGetValue(id, out var keep) ? keep : null, job.NoNewFile);
                _lastExpiredUtc[place] = now;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
            {
                // The drive went away or is let go meanwhile; it is tried again with the next call.
            }
        }
    }

    /// <summary>Deletes files set aside on this destination before their time, because the user has said so (R-CPY-002.C5).</summary>
    public void MakeRoom(Guid linkId, IReadOnlyList<SetAsideFile> files)
    {
        if (Task.Links.FirstOrDefault(l => l.Id == linkId) is not { } link
            || _places.Resolve(link.DestinationId) is not { } backup)
        {
            return;
        }

        using var job = _work.Begin(backup);
        if (job is null)
        {
            return;
        }

        try
        {
            _setAside.Delete(backup, files, job.NoNewFile);
        }
        catch (OperationCanceledException)
        {
            // The drive is let go; what was not deleted is offered again when there is still too little room.
        }
    }

    /// <summary>The oldest files set aside that make up the missing room, or none when all of them do not.</summary>
    private List<SetAsideFile> OldestFor(string backup, long missing)
    {
        var offer = new List<SetAsideFile>();
        try
        {
            foreach (var file in _setAside.List(backup))
            {
                offer.Add(file);
                missing -= file.Size;
                if (missing <= 0)
                {
                    return offer;
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nothing is offered that cannot be listed.
        }

        return [];
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    private static RunResult NotStarted(IReadOnlyList<AwayFolder> away) => new(RunOutcome.NotStarted, 0, 0, []) { Away = away };

    private string NameOf(Link link) =>
        _store.GetPlaces().FirstOrDefault(p => p.Id == link.DestinationId) is { } place ? _places.Describe(place) : "";

    /// <summary>To be called with _recording.</summary>
    private DestinationFacts FactsOf(SyncTask task, Link link, string folder, IReadOnlyList<AwayFolder> away)
    {
        var isRunning = _runningLink == link.Id;
        var last = isRunning ? _runBefore : _store.GetLastRun(link.Id);
        var isLarge = link.Matched && last?.Outcome == RunOutcome.Held;
        if (isLarge && _store.GetWaiting(link.Id).Count == 0)
        {
            (isLarge, last) = (false, null); // the question was withdrawn; how it stands is up to the last success
        }

        return new(link.Id, folder, new LinkFacts(link.CreatedUtc, RemindDaysOf(task, link))
        {
            LastSuccessUtc = LastSuccessOf(task, link),
            LastRun = last,
            LastRemindedUtc = _remindedUtc.TryGetValue(link.Id, out var reminded) ? reminded : link.LastRemindedUtc,
            IsRunning = isRunning,
            IsPaused = task.Paused || _scheduler.IsPaused,
            Away = away,
            OpenQuestions = _store.GetQuestions().Count(q => q.LinkId == link.Id && q.Answer is null),
        })
        {
            IsLargeHeld = isLarge,
            Large = !isLarge ? null
                : Unanswered(link.Id) is [var next, ..] ? next
                : _large.GetValueOrDefault(link.Id) is [var first, ..] ? first : null,
        };
    }

    /// <summary>A folder that nobody has looked for yet is not counted.</summary>
    private AwayFolder[] FindAway(PlaceFound? original, string folder, PlaceFound? backup) =>
        [.. new[] { (OriginalFolder, original), (folder, backup) }
            .Where(f => f.Item2 is { State: not PlaceState.Present })
            .Select(f => new AwayFolder(f.Item1, f.Item2!.State, f.Item2.LastSeenUtc))];

    /// <summary>R-BAK-002.C5.</summary>
    private Link NewLink(Place destination) => new(
        Guid.NewGuid(), destination.Id,
        TaskSetup.RemindDaysFor(_store.GetDrives().Any(d => d.Id == destination.DriveId && d.OffSite)), Now);

    /// <summary>
    /// Marks the folders that are from before folders were marked (R-DAT-001.C8). One that cannot be marked now is tried
    /// again with the next run. A folder that has the marker of another place becomes that place, and its links start again.
    /// </summary>
    private void MarkFolders()
    {
        var task = Task;
        var used = task.Links.Select(l => l.DestinationId).Append(task.SourceId).ToHashSet();
        var now = _store.GetPlaces().Where(p => p is { HasMarker: false, DriveId: null } && used.Contains(p.Id))
            .ToDictionary(p => p.Id, p => Mark(p, task.Purpose, p.Id == task.SourceId ? PlaceSide.Source : PlaceSide.Destination));
        lock (_changing)
        {
            task = Task;
            var marked = task with
            {
                SourceId = now.GetValueOrDefault(task.SourceId, task.SourceId),
                Links = [.. task.Links.Select(l => l with { DestinationId = now.GetValueOrDefault(l.DestinationId, l.DestinationId) })],
            };
            if (marked.SourceId != task.SourceId || !marked.Links.SequenceEqual(task.Links))
            {
                _store.SaveTask(marked);
            }
        }
    }

    private Guid Mark(Place place, TaskPurpose purpose, PlaceSide side)
    {
        using var job = _work.Begin(place.Location);
        return job is null ? place.Id : _places.Choose(place.Location, purpose, side).Place?.Id ?? place.Id;
    }
}
