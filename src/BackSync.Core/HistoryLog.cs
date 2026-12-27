namespace BackSync.Core;

/// <summary>
/// Writes the history (A-HLT-1.P2). A failure to do so is reported and never ends what it is about: files are worth more
/// than notes about them.
/// </summary>
public sealed class HistoryLog(IHistoryStore store, TimeProvider time)
{
    public const int Days = 90;

    public event Action<Exception>? Failed;

    internal DateTime Now => time.GetUtcNow().UtcDateTime;

    internal IHistoryStore Store => store;

    /// <summary>Starts an entry to which files are added.</summary>
    public HistoryRun Begin(HistoryEntry entry)
    {
        long? id = null;
        Try(() => id = store.AddHistory(entry with { StartedUtc = Now }));
        return id is { } known ? new HistoryRun(this, known, Now) : HistoryRun.None;
    }

    /// <summary>Adds something that happened at once.</summary>
    public void Add(HistoryEntry entry) => Try(() => store.AddHistory(entry with { StartedUtc = Now, EndedUtc = Now }));

    /// <summary>To be called when a place has another state than at the last look (C2).</summary>
    public void Look(IStore known, PlaceRegistry places, Guid placeId)
    {
        ArgumentNullException.ThrowIfNull(known);
        ArgumentNullException.ThrowIfNull(places);
        Try(() =>
        {
            // One that is there but cannot be used, or that is about to be unplugged, has neither left nor come back.
            if (places.Last(placeId) is not { State: PlaceState.Present or PlaceState.Away } found
                || known.GetPlaces().FirstOrDefault(p => p.Id == placeId) is not { } place
                || (place.DriveId is null && place.Kind != PlaceKind.Network))
            {
                return;
            }

            // A drive or a computer has left when it has, and not when one of its folders is gone.
            var name = places.NameOf(placeId);
            var isThere = found.State == PlaceState.Present;
            if (!isThere && (place.DriveId is { } drive
                ? places.IsDriveThere(drive)
                : known.GetPlaces().Any(p => p.Kind == PlaceKind.Network && places.NameOf(p.Id) == name
                    && places.Last(p.Id)?.State == PlaceState.Present)))
            {
                return;
            }

            store.NotePresence(place.DriveId?.ToString() ?? name, name, place.DriveId is not null, isThere, found.LastSeenUtc, Now);
        });
    }

    /// <summary>Deletes what is older than 90 days (C3).</summary>
    public void DeleteOld() => Try(() => store.DeleteHistory(Now.AddDays(-Days)));

    internal void Try(Action write)
    {
        try
        {
            write();
        }
        catch (Exception e)
        {
            Failed?.Invoke(e);
        }
    }
}

/// <summary>The entry of something that is going on. Each file is noted at the moment when it was changed.</summary>
public sealed class HistoryRun
{
    private readonly HistoryLog? _log;
    private readonly long _id;
    private readonly DateTime _startedUtc;
    private int _notes;
    private int _asked;
    private int _toFirst;

    private HistoryRun()
    {
    }

    internal HistoryRun(HistoryLog log, long id, DateTime startedUtc) => (_log, _id, _startedUtc) = (log, id, startedUtc);

    /// <summary>Writes nothing about what happens.</summary>
    public static HistoryRun None { get; } = new();

    /// <summary>
    /// Writes what the store remembers about the file, with the note in the same step, so that neither is there without
    /// the other. When that fails it is written without the note.
    /// </summary>
    public void Write(Action<HistoryNote?> write, HistoryItem item)
    {
        ArgumentNullException.ThrowIfNull(write);
        var isWritten = false;
        _log?.Try(() =>
        {
            write(NoteOf(item));
            isWritten = true;
        });
        if (isWritten)
        {
            Count(item);
        }
        else
        {
            write(null);
        }
    }

    /// <summary>Notes a file about which the store remembers nothing else.</summary>
    public void Add(HistoryItem item) => _log?.Try(() =>
    {
        _log.Store.AddNote(NoteOf(item));
        Count(item);
    });

    /// <summary>Ends the entry with the result of a run.</summary>
    public void End(RunResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        HistoryItem[] waiting =
        [
            .. result.Large.SelectMany(l => l.Files).Select(f => f.Path)
                .Concat(result.Held is { } held ? held.Replaced.Concat(held.Removed).Select(f => f.Path) : [])
                .Concat((result.Comparison?.Different ?? []).Select(q => q.Path))
                .Distinct(PathNames.Comparer).Select(p => new HistoryItem(p, FileAct.Asked)),
        ];
        End(new HistoryEnd(default, result.Outcome)
        {
            Copied = result.Copied, Replaced = result.Replaced, Removed = result.Removed, Asked = _asked + waiting.Length,
            MissingBytes = result.MissingBytes,
            Left = [.. result.Skipped.Select(s => new HistoryItem(s.Path, FileAct.Skipped, Reason: s.Reason.ToString())), .. waiting],
        });
    }

    internal void End(HistoryEnd end)
    {
        if (_log is not null)
        {
            _log.Try(() => _log.Store.EndHistory(_id, end with { EndedUtc = _log.Now, ToFirst = _toFirst }));
        }
    }

    /// <summary>Ends the entry when what it is about has failed: it says what was done until then.</summary>
    public void Cut() => _log?.Try(() => _log.Store.CutHistory(_id));

    /// <summary>Forgets the entry, because nothing was begun after all.</summary>
    public void Forget() => _log?.Try(() => _log.Store.RemoveHistory(_id));

    private HistoryNote NoteOf(HistoryItem item) =>
        new(_id, _notes, (int)Math.Clamp((_log!.Now - _startedUtc).TotalSeconds, 0, int.MaxValue), item);

    private void Count(HistoryItem item)
    {
        _notes++;
        _asked += item.Act == FileAct.Asked ? 1 : 0;
        _toFirst += item is { Act: FileAct.Copied or FileAct.Replaced, Side: Side.A } ? 1 : 0;
    }
}
