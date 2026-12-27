using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A line of the history: an entry, or what an entry did with one file (SCR-HIST-01.E3).</summary>
public sealed class HistoryRow
{
    internal HistoryRow(HistoryEntry entry, DateTime atUtc, HistoryTask task, string what, bool isProblem, TimeProvider time)
    {
        (Entry, AtUtc, Owner, What, IsProblem) = (entry, atUtc, task, what, isProblem);
        var zone = time.LocalTimeZone;
        var local = TimeZoneInfo.ConvertTimeFromUtc(atUtc, zone);
        Date = Texts.Format(Texts.TaskOn, local);
        When = local.Date == TimeZoneInfo.ConvertTimeFromUtc(time.GetUtcNow().UtcDateTime, zone).Date ? Texts.Format(Texts.TaskToday, local) : Date;
    }

    public string When { get; }

    /// <summary>The name of the task, or a dash.</summary>
    public string TaskText => Task.Length == 0 ? Texts.RestoreNothing : Task;

    public string What { get; }

    /// <summary>The row as one sentence, for screen readers.</summary>
    public string Announcement => Task.Length == 0 ? Texts.Format(Texts.HistoryRowNoTask, When, What) : Texts.Format(Texts.HistoryRow, When, Task, What);

    /// <summary>The row as a line of a text that is read on another day.</summary>
    internal string Line => Task.Length == 0 ? Texts.Format(Texts.HistoryLineNoTask, Date, What) : Texts.Format(Texts.HistoryLine, Date, Task, What);

    internal HistoryEntry Entry { get; }

    internal DateTime AtUtc { get; }

    internal HistoryTask Owner { get; }

    internal bool IsProblem { get; }

    private string Task => Owner.Name ?? "";

    private string Date { get; }
}

/// <summary>What happened to a file of the entry that is open.</summary>
public sealed class HistoryFile(string what)
{
    public string Announcement => what;
}

/// <summary>A task whose entries can be shown alone.</summary>
/// <param name="Id">Null for one that was removed, of which only the name is known.</param>
/// <param name="Name">What it is called now, or was called when it was removed; null for all tasks, or none.</param>
public sealed record HistoryTask(Guid? Id, string? Name);

/// <summary>"History": what happened during the last 90 days, and what happened to a file (SCR-HIST-01, R-HLT-002).</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class HistoryViewModel : INotifyPropertyChanged, IDisposable
{
    /// <summary>So many files are found at most. More of them would tell nobody anything.</summary>
    public const int MostFound = 5000;

    private readonly IHistoryStore _store;
    private readonly Func<IReadOnlyList<SyncTask>> _readTasks;
    private readonly Action<string>? _save;
    private readonly TimeProvider _time;
    private readonly RelayCommand _saveAs;
    private CancellationTokenSource _searching = new();
    private Dictionary<Guid, string> _names = [];
    private HistoryRow[]? _entries;
    private HistoryRow[]? _found;
    private bool _isFailed;
    private int _opened;

    /// <param name="tasks">The tasks as they are now.</param>
    /// <param name="save">Asks where to and writes the text there. It throws when that fails; null when nothing can be saved.</param>
    public HistoryViewModel(
        IHistoryStore store, Func<IReadOnlyList<SyncTask>> tasks, Action<string>? save = null, TimeProvider? time = null,
        DriveChecksViewModel? checks = null)
    {
        (_store, _readTasks, _save, _time) = (store, tasks, save, time ?? TimeProvider.System);
        _saveAs = new RelayCommand(Save, () => _save is not null && Rows.Count > 0);
        Tasks = new(Filter, (new HistoryTask(null, null), Texts.HistoryAllTasks, null));
        Tasks.Chosen = Tasks.Items[0];
        Checks = checks;
        _ = checks?.RefreshAsync();
        Working = ReadAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>What the last check of each drive found, and "Copy them again" (E4).</summary>
    public DriveChecksViewModel? Checks { get; }

    /// <summary>Part of a name or of a folder; upper and lower case are the same (E1).</summary>
    public string Search
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                if (_entries is not null)
                {
                    Working = FindAsync();
                }
            }
        }
    } = "";

    /// <summary>All tasks, or one of them; also one that was removed (E2).</summary>
    public Choices<HistoryTask> Tasks { get; private set; }

    /// <summary>Whether only what was not done, or not without the user, is listed (E2).</summary>
    public bool OnlyProblems
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Filter();
            }
        }
    }

    /// <summary>What is listed, the latest first (E3). It is replaced when something else is to be listed.</summary>
    public IReadOnlyList<HistoryRow> Rows { get; private set; } = [];

    /// <summary>Choosing a row opens its entry (E3).</summary>
    public HistoryRow? Selected
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Working = OpenAsync();
            }
        }
    }

    /// <summary>What happened to the files of the entry that is open.</summary>
    public IReadOnlyList<HistoryFile> Files { get; private set; } = [];

    public bool HasFiles => Files.Count > 0;

    /// <summary>The sentence of the entry that is open.</summary>
    public string? Opened { get; private set; }

    /// <summary>What the list of files does not name, otherwise null.</summary>
    public string? FilesNote { get; private set; }

    /// <summary>Why nothing is listed (S1, S2), otherwise null.</summary>
    public string? NoRows => Rows.Count > 0 ? null
        : _isFailed ? Texts.HistoryUnreadable
        : _entries is null ? Texts.HistoryReading
        : _entries.Length == 0 ? Texts.HistoryNone
        : _found is { Length: 0 } ? Texts.HistoryNoMatch
        : Texts.HistoryNoChoice;

    /// <summary>That there is more than what was looked at, otherwise null.</summary>
    public string? Note { get; private set; }

    public string? Problem { get; private set; }

    /// <summary>"Save as a file…": what is listed, as plain text (I2).</summary>
    public ICommand SaveCommand => _saveAs;

    /// <summary>What was begun last, until it is done.</summary>
    public Task Working { get; private set; }

    public void Dispose() => _searching.Cancel();

    private async Task ReadAsync()
    {
        try
        {
            (_names, _entries) = await Task.Run(() =>
            {
                var names = _readTasks().ToDictionary(t => t.Id, t => t.Name);
                return (names, _store.GetHistory().Select(e => RowOf(e, names)).ToArray());
            });
        }
        catch (Exception)
        {
            _isFailed = true;
            Show();
            return;
        }

        var tasks = _entries.Select(r => r.Owner).Where(t => t.Name is not null).Distinct();
        Tasks = new(Filter, tasks.OrderBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(t => (t, t.Name!, (string?)null)).Prepend((new HistoryTask(null, null), Texts.HistoryAllTasks, null)));
        Tasks.Chosen = Tasks.Items[0];
        await FindAsync();
    }

    private async Task FindAsync()
    {
        var before = _searching;
        _searching = new CancellationTokenSource();
        var stop = _searching.Token;
        await before.CancelAsync();
        var text = Search.Trim();
        try
        {
            var (names, entries) = (_names, _entries!);
            var (rows, isMore) = text.Length == 0 ? (null, false) : await Task.Run(() => Find(text, names, entries, stop), stop);
            if (!stop.IsCancellationRequested)
            {
                (_found, _isFailed, Note) = (rows, false, isMore ? Texts.Format(Texts.HistoryOnlyLatest, MostFound) : null);
                Filter();
            }
        }
        catch (Exception) when (stop.IsCancellationRequested)
        {
            // something else is looked for by now
        }
        catch (Exception)
        {
            (_found, _isFailed, Note) = ([], true, null);
            Filter();
        }
    }

    /// <summary>The files with the text in their path, and the entries with it in the name of their task, folder or drive.</summary>
    private (HistoryRow[] Rows, bool IsMore) Find(string text, Dictionary<Guid, string> names, HistoryRow[] entries, CancellationToken stop)
    {
        var key = PathNames.Key(text);
        var files = _store.FindInHistory(text, MostFound, stop);
        var rows = files.Select(f => new HistoryRow(
                f.Entry, f.AtUtc, TaskOf(f.Entry, names), HistoryTexts.Of(f.Entry, f.Item), f.Item.Act == FileAct.Skipped
                    || (f.Item.Act == FileAct.Asked && f.Entry.Kind != HistoryKind.FileAnswer), _time))
            .Concat(entries.Where(r => r.Entry.Path is null
                && new[] { r.Owner.Name ?? "", r.Entry.From, r.Entry.To }.Any(n => PathNames.Key(n).Contains(key, StringComparison.Ordinal))));
        return ([.. rows.OrderByDescending(r => r.AtUtc)], files.Count == MostFound); // the order of equal times stays
    }

    private void Filter()
    {
        var task = Tasks.Chosen?.Value;
        Rows = [.. (_found ?? _entries ?? []).Where(r => (!OnlyProblems || r.IsProblem) && (task?.Name is null || r.Owner == task))];
        Selected = null;
        Show();
    }

    private async Task OpenAsync()
    {
        var opening = ++_opened;
        (Files, Opened, FilesNote) = ([], Selected is null ? null : HistoryTexts.Of(Selected.Entry), null);
        Show();
        if (Selected?.Entry is not { } entry)
        {
            return;
        }

        try
        {
            var (files, changed) = await Task.Run(() =>
            {
                var all = _store.GetHistoryFiles(entry.Id);
                return (all.Select(f => new HistoryFile(HistoryTexts.Of(entry, f))).ToArray(), all.Count(f => f.Act is not (FileAct.Skipped or FileAct.Asked)));
            });
            if (opening != _opened)
            {
                return;
            }

            Files = files;
            FilesNote = entry is { Kind: HistoryKind.Run, Purpose: TaskPurpose.Checkpoint } ? Texts.HistoryFilesCheckpoint
                : entry.Kind == HistoryKind.Check ? Texts.HistoryFilesCheck
                : changed < entry.Changed ? Texts.HistoryFilesMissing
                : files.Length == 0 ? Texts.HistoryFilesNone : null;
        }
        catch (Exception) when (opening == _opened)
        {
            FilesNote = Texts.HistoryUnreadable;
        }
        catch (Exception)
        {
            return; // another one is open by now
        }

        Show();
    }

    private void Save()
    {
        Problem = null;
        try
        {
            _save!(string.Concat(Rows.Select(r => r.Line + Environment.NewLine)));
        }
        catch (Exception)
        {
            Problem = Texts.HistoryNotSaved.Text;
        }

        Show();
    }

    private HistoryRow RowOf(HistoryEntry entry, Dictionary<Guid, string> names) =>
        new(entry, entry.StartedUtc, TaskOf(entry, names), HistoryTexts.Of(entry), HistoryTexts.IsProblem(entry), _time);

    /// <summary>The task as it is called now. Files that were got back carry only the name of theirs.</summary>
    private static HistoryTask TaskOf(HistoryEntry entry, Dictionary<Guid, string> names)
    {
        if (entry.TaskId is { } id && names.TryGetValue(id, out var name))
        {
            return new(id, name);
        }

        if (entry.Task.Length == 0)
        {
            return new(null, null);
        }

        var same = entry.TaskId is null ? names.FirstOrDefault(n => n.Value == entry.Task) : default;
        return new(same.Value is null ? null : same.Key, entry.Task);
    }

    private void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _saveAs.RaiseCanExecuteChanged();
    }
}
