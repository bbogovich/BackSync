namespace BackSync.Core;

/// <summary>What an entry of the history is about (R-HLT-002). The names are part of the layout of the store.</summary>
public enum HistoryKind
{
    /// <summary>A backup, a synchronisation or a checkpoint.</summary>
    Run,

    /// <summary>The files of a large change were put back.</summary>
    PutBack,

    /// <summary>The user got files back.</summary>
    Restore,

    /// <summary>Getting files back was undone.</summary>
    Undo,

    /// <summary>The user answered a question about a file.</summary>
    FileAnswer,

    /// <summary>The user agreed to the changes for which a run waited.</summary>
    Agreed,

    /// <summary>The user said what happens to the files that differ, when two folders are matched for the first time.</summary>
    MatchAnswer,

    /// <summary>The user said which drive a connected one is.</summary>
    DriveAnswer,

    DriveLeft,
    DriveBack,

    /// <summary>A folder on the network could not be reached any more.</summary>
    PlaceLeft,
    PlaceBack,

    /// <summary>Copies on a drive or network place were read and compared (R-HLT-003). Copied counts the files read.</summary>
    Check,

    /// <summary>Damaged files of a backup were copied again.</summary>
    Repair,
}

/// <summary>What was done with a file (M-RIT-1.F2). The names are part of the layout of the store.</summary>
public enum FileAct
{
    Copied,
    Replaced,
    Removed,
    Skipped,
    Asked,
}

/// <summary>A file of an entry (M-RIT-1).</summary>
/// <param name="Side">The side that was changed; null when nothing was.</param>
/// <param name="Reason">The name of the <see cref="SkipReason"/> or <see cref="RestoreReason"/> when it was left as it is.</param>
public sealed record HistoryItem(string Path, FileAct Act, Side? Side = null, string? Reason = null);

/// <summary>Something that happened. It holds the names as they were then, because tasks and drives change and go.</summary>
/// <param name="Id">Given by the store; a later entry has a higher one.</param>
public sealed record HistoryEntry(long Id, HistoryKind Kind, DateTime StartedUtc)
{
    public DateTime? EndedUtc { get; init; }

    public Guid? TaskId { get; init; }

    public Guid? LinkId { get; init; }

    public string Task { get; init; } = "";

    /// <summary>The name of the first side: the original, or what files were taken from.</summary>
    public string From { get; init; } = "";

    /// <summary>The name of the second side, or of the drive or folder that the entry is about.</summary>
    public string To { get; init; } = "";

    public TaskPurpose? Purpose { get; init; }

    /// <summary>For a run and what is like one. One that was cut off is stopped.</summary>
    public RunOutcome? Outcome { get; init; }

    public int Copied { get; init; }

    public int Replaced { get; init; }

    public int Removed { get; init; }

    public int Skipped { get; init; }

    /// <summary>The files about which the user was asked, or agreed.</summary>
    public int Asked { get; init; }

    /// <summary>How many of the copied and replaced files were written to the first side.</summary>
    public int ToFirst { get; init; }

    /// <summary>What was missing on the drive when there was no room.</summary>
    public long MissingBytes { get; init; }

    /// <summary>The file that was answered about.</summary>
    public string? Path { get; init; }

    /// <summary>The name of the answer.</summary>
    public string? Answer { get; init; }

    /// <summary>Since when a drive or folder that is back was away.</summary>
    public DateTime? SinceUtc { get; init; }

    public int Changed => Copied + Replaced + Removed;
}

/// <summary>A file that was changed or asked about, to be written together with what the store remembers about it.</summary>
/// <param name="Seconds">Since the start of the entry.</param>
public sealed record HistoryNote(long EntryId, int Number, int Seconds, HistoryItem Item);

/// <summary>What was found for a search: a file and the entry that it belongs to.</summary>
public sealed record FoundInHistory(HistoryEntry Entry, HistoryItem Item, DateTime AtUtc);

/// <summary>How an entry ended.</summary>
/// <param name="Left">The files that were left as they are, each with its reason, or waiting for an answer.</param>
public sealed record HistoryEnd(DateTime EndedUtc, RunOutcome Outcome)
{
    public int Copied { get; init; }

    public int Replaced { get; init; }

    public int Removed { get; init; }

    public int Asked { get; init; }

    public int ToFirst { get; init; }

    public long MissingBytes { get; init; }

    public IReadOnlyList<HistoryItem> Left { get; init; } = [];
}

/// <summary>What happened, kept for 90 days (R-HLT-002). It may be called from any thread.</summary>
public interface IHistoryStore
{
    /// <summary>
    /// Adds an entry and returns its id. One without an end is going on: it is not listed before
    /// <see cref="EndHistory"/> or <see cref="CutHistory"/>.
    /// </summary>
    long AddHistory(HistoryEntry entry);

    /// <summary>Notes a file without anything else to write.</summary>
    void AddNote(HistoryNote note);

    /// <summary>
    /// Ends an entry. A run that did nothing, and left as it is what the run before it had left, is not kept (C5).
    /// </summary>
    void EndHistory(long entryId, HistoryEnd result);

    /// <summary>Ends an entry of which only the notes are known. It reads as stopped.</summary>
    void CutHistory(long entryId);

    void RemoveHistory(long entryId);

    /// <summary>All entries that have ended, the latest first.</summary>
    IReadOnlyList<HistoryEntry> GetHistory();

    /// <summary>The files of an entry: what was done in the order in which it was done, then what was left.</summary>
    IReadOnlyList<HistoryItem> GetHistoryFiles(long entryId);

    /// <summary>The files with the text in their path, whatever the case, the latest first (C4).</summary>
    IReadOnlyList<FoundInHistory> FindInHistory(string text, int limit, CancellationToken cancellationToken);

    /// <summary>
    /// Records that a drive or a folder on the network has left or is back, when that is news.
    /// </summary>
    /// <param name="key">The drive, or the computer on the network.</param>
    /// <param name="seenUtc">When it was last there, for one that has left.</param>
    void NotePresence(string key, string name, bool isDrive, bool isPresent, DateTime? seenUtc, DateTime nowUtc);

    /// <summary>
    /// Deletes what started before then (C3). The last run of a link and its last finished one stay as results, because
    /// the status and the next run follow from them; only their entries go.
    /// </summary>
    void DeleteHistory(DateTime beforeUtc);
}
