using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A task that saves checkpoints, and how to look into them. The functions are not for the thread of the user interface.</summary>
/// <param name="Card">Null for what was found on a drive that this computer does not know.</param>
/// <param name="Folder">Its original, as <see cref="PlaceRegistry.Describe"/> calls it.</param>
/// <param name="Away">The destinations whose checkpoints cannot be listed now.</param>
/// <param name="Open">Opens a copy of the version that the checkpoint holds; false when that failed.</param>
public sealed record CheckpointSource(
    TaskCard? Card, string Folder, Func<IReadOnlyList<TaskCheckpoint>> List, Func<IReadOnlyList<string>> Away,
    CompareFiles Compare, Func<TaskCheckpoint, string, CancellationToken, bool> Open)
{
    /// <summary>Where its files were; null when that is not known here, as for a drive of another computer.</summary>
    public RestoreTarget? Original { get; init; }

    /// <summary>Where to copy the files of a checkpoint from; null when that is not known any more.</summary>
    public Func<TaskCheckpoint, RestoreSource?>? From { get; init; }

    /// <summary>It is a backup and no checkpoint, so that no list tells how its files should be.</summary>
    internal bool IsLive { get; init; }
}

/// <summary><see cref="StoredTask.Compare"/>.</summary>
public delegate CheckpointComparison CompareFiles(
    TaskCheckpoint checkpoint, Action<CheckpointComparison>? listed, Action<int, FileSinceCheckpoint>? read, CancellationToken cancellationToken);

/// <summary>Which files are listed (SCR-REST-01.E3).</summary>
public enum RestoreFilter
{
    Deleted,
    Changed,
    All,
}

/// <summary>"Get files back": what was deleted or changed since a checkpoint (SCR-REST-01, R-RST-001), and putting it back (R-RST-002).</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed partial class RestoreViewModel : INotifyPropertyChanged, IDisposable
{
    // Results that come one by one are shown together, so that the list stays usable meanwhile.
    private static readonly TimeSpan Between = TimeSpan.FromMilliseconds(300);

    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly IReadOnlyList<CheckpointSource> _sources;
    private readonly ICommand? _setUp;
    private readonly RelayCommand _open;
    private readonly RelayCommand _again;
    private TaskCheckpoint? _wanted;
    private TaskCheckpoint? _compared;
    private readonly CancellationTokenSource _closed = new();
    private CancellationTokenSource _stop = new();
    private FileRow[]? _all;
    private int[] _counts = [];
    private IReadOnlyList<string> _away = [];
    private ComparisonState? _state;
    private int _missing;
    private int _reads;
    private string _shownPlaces = "";
    private bool _isRead;
    private bool _isOpening;
    private bool _isClosed;

    /// <param name="setUp">Sets up a task that saves checkpoints, for when there is none.</param>
    /// <param name="restoring">Null when files can only be looked at.</param>
    /// <param name="chosen">The checkpoint to begin with (I1); otherwise the newest one of the first folder.</param>
    public RestoreViewModel(IReadOnlyList<CheckpointSource> sources, ICommand? setUp = null, TaskCheckpoint? chosen = null,
        Restoring? restoring = null, TimeProvider? time = null)
    {
        (_sources, _setUp, _wanted, _restoring, _time) = (sources, setUp, chosen, restoring, time ?? TimeProvider.System);
        _putBack = new RelayCommand(() => Put(Folders?.Chosen?.Value.Original), CanPutBack);
        _putElsewhere = new RelayCommand(PutElsewhere, CanPutElsewhere);
        _tickFolder = new RelayCommand(TickFolder, () => FolderOfSelected is { Length: > 0 });
        _tickListed = new RelayCommand(() => Tick(Rows, true), () => Rows.Count > 0);
        _untick = new RelayCommand(() => Tick(_all ?? [], false), () => _ticked > 0);
        _lookOn = new RelayCommand(
            () =>
            {
                if (_restoring?.ChooseFolder(Texts.RestoreChooseDrive) is { } folder)
                {
                    Working = LookOnAsync(folder);
                }
            },
            () => _restoring is not null && !_isLooking);
        _open = new RelayCommand(() => _ = OpenAsync(), () => Selected is not null && !_isOpening);
        _again = new RelayCommand(() => _ = CompareAgainAsync(), () => !IsComparing && Folders?.Chosen is not null);
        Filters = new(OnFilter, (RestoreFilter.Deleted, "", null), (RestoreFilter.Changed, "", null), (RestoreFilter.All, "", null));
        Checkpoints = new(null);
        Folders = new(OnFolder, sources.Select(s => (s, NameOf(s), (string?)null)));
        foreach (var source in sources)
        {
            source.Card!.PropertyChanged += OnCardChanged;
        }

        if (restoring is not null)
        {
            Removed = new(restoring.Files, restoring.Action, _time);
            Sections = new(
                OnSection, (RestoreSection.Checkpoint, Texts.RestoreFromCheckpoint, null), (RestoreSection.Removed, Texts.RestoreRemoved, null));
            Sections.Choose(RestoreSection.Checkpoint);
            restoring.Action.PropertyChanged += OnRestoring;
            restoring.Action.Ended += OnRestored;
        }

        Filters.Choose(RestoreFilter.Deleted);
        if ((sources.FirstOrDefault(s => chosen is not null && s.Card!.Backups.Any(b => b.Id == chosen.LinkId)) ?? (sources.Count > 0 ? sources[0] : null)) is { } first)
        {
            Folders.Choose(first);
        }

        Show();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The folders with checkpoints (E1).</summary>
    public Choices<CheckpointSource> Folders { get; private set; }

    /// <summary>The finished checkpoints of the folder on the places that are connected, the newest first (E2).</summary>
    public Choices<TaskCheckpoint> Checkpoints { get; private set; }

    /// <summary>"Deleted", "Changed" and "All files", each with its number (E3).</summary>
    public Choices<RestoreFilter> Filters { get; }

    /// <summary>Part of a name or of a folder; upper and lower case are the same (C4).</summary>
    public string Search
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Filter();
                Show();
            }
        }
    } = "";

    /// <summary>The files that are listed (E4), by name. It is replaced when others are to be listed.</summary>
    public ObservableCollection<FileRow> Rows { get; private set; } = [];

    public FileRow? Selected
    {
        get;
        set
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TickFolderText)));
            _open.RaiseCanExecuteChanged();
            _tickFolder.RaiseCanExecuteChanged();
        }
    }

    /// <summary>What is known of the chosen checkpoint so far, for whoever gets files back; null before that.</summary>
    public IEnumerable<FileSinceCheckpoint>? Known => _all?.Select(r => r.File);

    public bool IsComparing { get; private set; }

    /// <summary>There is no checkpoint yet (S1). It is not said when some could be on a drive that is away.</summary>
    public bool IsEmpty => Folders.Items.Count == 0 || (_isRead && Checkpoints.Items.Count == 0 && _away.Count == 0);

    public bool HasCheckpoints => Checkpoints.Items.Count > 0;

    /// <summary>"Save one now", or setting it up when no task saves checkpoints (S1).</summary>
    public string SaveText => _sources.Count == 0 ? Texts.PurposeCheckpoint : Texts.SaveOneNow;

    public ICommand? SaveCommand => _sources.Count == 0 ? _setUp : Folders.Chosen?.Value.Card?.UpdateCommand;

    /// <summary>How far it is, or what came of it.</summary>
    public string? Status
    {
        get
        {
            if (Folders.Chosen?.Value is not { } source)
            {
                return null;
            }

            if (!_isRead)
            {
                return Texts.TaskCheckpointsReading;
            }

            if (Checkpoints.Chosen is not { } checkpoint)
            {
                return source.Card is { IsRunning: true } card ? card.StatusText : IsEmpty ? null : Texts.TaskCheckpointsNone;
            }

            if (IsComparing)
            {
                return _all is null ? Texts.RestoreComparing
                    : Texts.Format(Texts.RestoreReading, LargeChangeViewModel.FilesOf(Count(FileChange.ToBeRead)));
            }

            if (_state != ComparisonState.Complete)
            {
                return null; // the problem says it
            }

            var date = Local(source, checkpoint.Value.Checkpoint.TakenUtc);
            var (deleted, changed) = (Count(FileChange.Deleted), Count(FileChange.Changed));
            return deleted + changed > 0 ? Texts.Format(Texts.RestoreFound, deleted, changed, date)
                : Count(FileChange.Unknown) == 0 ? Texts.Format(Texts.RestoreNoChange, date) // S3
                : Texts.Format(Texts.RestoreNothingFound, date);
        }
    }

    /// <summary>What cannot be told: files that were not compared, that the checkpoint lacks, and drives that are away.</summary>
    public string? Note
    {
        get
        {
            var unknown = _state == ComparisonState.Complete && !IsComparing ? Count(FileChange.Unknown) : 0;
            var isFound = Folders.Chosen?.Value is { Card: null } && _all is not null;
            string?[] parts =
            [
                isFound ? Texts.RestoreUnknownDrive : null,
                isFound && Folders.Chosen!.Value.IsLive ? Texts.RestoreNoList : null,
                unknown switch
                {
                    0 => null,
                    1 => Texts.RestoreUnknownOne,
                    _ => Texts.Format(Texts.RestoreUnknownMany, unknown),
                },
                _missing switch
                {
                    0 => null,
                    1 => Texts.RestoreMissingOne,
                    _ => Texts.Format(Texts.RestoreMissingMany, _missing),
                },
                _away.Count == 0 ? null : Texts.Format(Texts.RestoreAway, string.Join(", ", _away)),
            ];
            var text = string.Join("\n", parts.Where(p => p is not null));
            return text.Length == 0 ? null : text;
        }
    }

    /// <summary>Why the comparison did not come to its end, or a version could not be opened; otherwise null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Why no file is listed, otherwise null.</summary>
    public string? NoRows => Rows.Count > 0 || _all is null ? null
        : Search.Trim().Length > 0 ? Texts.Format(Texts.RestoreNoMatch, Search.Trim())
        : Filters.Chosen?.Value switch
        {
            RestoreFilter.Deleted => Texts.RestoreNoDeleted,
            RestoreFilter.Changed when !IsComparing => Texts.RestoreNoChanged,
            _ => null,
        };

    /// <summary>Opens the version of the checkpoint as a copy (C5).</summary>
    public ICommand OpenCommand => _open;

    public ICommand AgainCommand => _again;

    /// <summary>The last look for checkpoints and the comparison after it, until they are done.</summary>
    public Task Working { get; private set; } = Task.CompletedTask;

    /// <summary>Looks for the checkpoints again, and compares the chosen one with the folder as it is now.</summary>
    public Task CompareAgainAsync()
    {
        _compared = null;
        return Working = ReadAsync();
    }

    public async Task OpenAsync()
    {
        if (_isOpening || Selected is not { } row || Folders.Chosen?.Value is not { } source || _compared is not { } checkpoint)
        {
            return;
        }

        _isOpening = true;
        Show();
        var stop = _stop.Token;
        var isOpen = false;
        try
        {
            isOpen = await Task.Run(() => source.Open(checkpoint, row.File.Then.Path, stop));
        }
        catch (Exception)
        {
            // told below
        }

        _isOpening = false;
        if (!stop.IsCancellationRequested)
        {
            Problem = isOpen ? null : Texts.FileNotOpened.With(checkpoint.Folder);
        }

        Show();
    }

    public void Dispose()
    {
        _isClosed = true;
        _stop.Cancel();
        _closed.Cancel();
        foreach (var source in _sources)
        {
            source.Card!.PropertyChanged -= OnCardChanged;
        }

        if (_restoring is not null)
        {
            _restoring.Action.PropertyChanged -= OnRestoring; // which goes on
            _restoring.Action.Ended -= OnRestored;
        }
    }

    /// <summary>Two tasks can save the same folder.</summary>
    private string NameOf(CheckpointSource source) =>
        source.Card is null || _sources.Count(s => s.Folder == source.Folder) == 1 ? source.Folder : $"{source.Folder} · {source.Card.Name}";

    private int Count(FileChange change) => _all is null ? 0 : _counts[(int)change];

    private void CountAll()
    {
        _counts = new int[Enum.GetValues<FileChange>().Length];
        foreach (var row in _all ?? [])
        {
            _counts[(int)row.File.Change]++;
        }

        CountTicked();
    }

    private void OnFolder()
    {
        _isRead = false;
        _away = [];
        Checkpoints = new(null);
        Clear();
        Working = ReadAsync();
    }

    /// <summary>The list can only be another one after a run, or when a place has come or gone.</summary>
    private void OnCardChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is TaskCard card && card == Folders.Chosen?.Value.Card)
        {
            if (!card.IsRunning && card.PlacesSeen != _shownPlaces)
            {
                Working = ReadAsync();
            }

            Show();
        }
    }

    private async Task ReadAsync()
    {
        if (Folders.Chosen?.Value is not { } source)
        {
            return;
        }

        var read = ++_reads;
        _shownPlaces = source.Card?.PlacesSeen ?? "";
        IReadOnlyList<TaskCheckpoint> found = [];
        IReadOnlyList<string> away = [];
        try
        {
            (found, away, _alsoIn) = await Task.Run(() => (
                source.List(), source.Away(), source.Original is { } original ? _restoring?.Files.AlsoIn(original) ?? [] : []));
        }
        catch (Exception)
        {
            away = [source.Card?.Name ?? source.Folder]; // not known, so not none
        }

        if (read != _reads || _isClosed)
        {
            return;
        }

        (_isRead, _away) = (true, away);
        var chosen = Checkpoints.Chosen?.Value ?? _wanted;
        var severalPlaces = found.DistinctBy(c => c.LinkId).Count() > 1;
        if (!found.SequenceEqual(Checkpoints.Items.Select(i => i.Value)))
        {
            Checkpoints = new(() => Working = CompareAsync(), found.Select(c => (c, TextOf(c), (string?)null)));
        }

        if (found.Count == 0)
        {
            Clear();
        }
        else if (Checkpoints.Chosen is null)
        {
            Checkpoints.Choose(found.FirstOrDefault(c => c.LinkId == chosen?.LinkId && c.Checkpoint.Id == chosen.Checkpoint.Id) ?? found[0]); // which compares it
            await Working;
        }
        else if (_compared is null)
        {
            await CompareAsync();
        }

        _wanted = null;
        Show();

        string TextOf(TaskCheckpoint c)
        {
            if (source.IsLive)
            {
                return Texts.RestoreAsItIs;
            }

            var text = $"{Texts.Format(Texts.TaskOn, Local(source, c.Checkpoint.TakenUtc))} · {LargeChangeViewModel.FilesOf(c.Checkpoint.FileCount)}";
            return severalPlaces ? $"{text} · {c.Folder}" : text;
        }
    }

    private async Task CompareAsync()
    {
        if (_isClosed || Folders.Chosen?.Value is not { } source || Checkpoints.Chosen?.Value is not { } checkpoint || checkpoint == _compared)
        {
            return;
        }

        Clear();
        var stop = _stop.Token;
        _compared = checkpoint;
        IsComparing = true;
        Show();
        var live = new Live(this, source, stop);
        CheckpointComparison? result = null;
        try
        {
            result = await Task.Run(() =>
            {
                var compared = source.Compare(checkpoint, live.Listed, live.Read, stop);
                live.Prepare(compared);
                return compared;
            });
        }
        catch (Exception)
        {
            // nothing is known; told below
        }

        if (stop.IsCancellationRequested)
        {
            return;
        }

        IsComparing = false;
        _state = result?.State ?? ComparisonState.ListUnreadable;
        if (result is not null)
        {
            live.Finish(result);
        }

        var date = source.IsLive ? Texts.RestoreAsItIs : Texts.Format(Texts.TaskOn, Local(source, checkpoint.Checkpoint.TakenUtc));
        Problem = _state switch
        {
            ComparisonState.OriginalAway when source.Card is null => null, // the note says it
            ComparisonState.OriginalAway => Texts.RestoreOriginalAway.With(source.Folder),
            ComparisonState.Stopped => Texts.RestoreStopped.With(source.Folder),
            ComparisonState.CheckpointAway => Texts.RestoreCheckpointAway.With(date, checkpoint.Folder),
            ComparisonState.ListUnreadable => Texts.RestoreListUnreadable.With(date),
            _ => null,
        };
        if (_state != ComparisonState.Complete && _all?.All(r => r.File.Change == FileChange.Unknown) == true)
        {
            Filters.Choose(RestoreFilter.All); // the only list with something in it, which can be opened
        }

        Show();
    }

    /// <summary>Shows nothing of the comparison that was, and ends it when it is still going on.</summary>
    private void Clear()
    {
        _stop.Cancel();
        _stop = new CancellationTokenSource();
        (_compared, _all, _state, _missing, IsComparing, Problem) = (null, null, null, 0, false, null);
        CountTicked();
        Filter();
        Show();
    }

    private void Take(FileRow[] rows, int missing)
    {
        (_all, _missing) = (rows, missing);
        CountAll();
        Filter();
        Show();
    }

    /// <summary>Shows what is known now of files that are listed already, without moving the list.</summary>
    private void Take(IEnumerable<(FileRow Row, FileSinceCheckpoint File)> results)
    {
        foreach (var (row, file) in results)
        {
            if (row.Take(file) && Filters.Chosen?.Value == RestoreFilter.Changed && IsListed(row, PathNames.Key(Typed)))
            {
                var (low, high) = (0, Rows.Count);
                while (low < high)
                {
                    var middle = (low + high) / 2;
                    (low, high) = Rows[middle].Order < row.Order ? (middle + 1, high) : (low, middle);
                }

                Rows.Insert(low, row);
            }
        }

        CountAll();
        Show();
    }

    private string Typed => Search.Trim().Replace('/', '\\');

    private void OnFilter()
    {
        Filter();
        Show();
    }

    private void Filter()
    {
        var key = PathNames.Key(Typed);
        var selected = Selected;
        Rows = [.. (_all ?? []).Where(r => IsListed(r, key))];
        Selected = selected is not null && Rows.Contains(selected) ? selected : null;
    }

    private bool IsListed(FileRow row, string key) => row.Matches(key) && Filters.Chosen?.Value switch
    {
        RestoreFilter.Deleted => row.File.Change == FileChange.Deleted,
        RestoreFilter.Changed => row.File.Change == FileChange.Changed,
        _ => true,
    };

    private void Post(Action action) => _context.Do(action);

    private void Show()
    {
        if (_isClosed)
        {
            return;
        }

        foreach (var filter in Filters.Items)
        {
            filter.Text = filter.Value switch
            {
                RestoreFilter.Deleted => Numbered(Texts.RestoreDeleted, Count(FileChange.Deleted)),
                RestoreFilter.Changed => Numbered(Texts.RestoreChanged, Count(FileChange.Changed)),
                _ => Numbered(Texts.RestoreAll, _all?.Length ?? 0),
            };
        }

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _open.RaiseCanExecuteChanged();
        _again.RaiseCanExecuteChanged();
        foreach (var command in (RelayCommand[])[_putBack, _putElsewhere, _tickFolder, _tickListed, _untick, _lookOn])
        {
            command.RaiseCanExecuteChanged();
        }

        string Numbered(string text, int count) => _all is null ? text : $"{text} ({count:N0})";
    }

    /// <summary>Brings the results of one comparison to the thread of the user interface.</summary>
    private sealed class Live(RestoreViewModel page, CheckpointSource source, CancellationToken stop)
    {
        // In the order of the checkpoint's list. Written before it is posted, and then only read.
        private FileRow[]? _rows;
        private List<(FileRow, FileSinceCheckpoint)> _waiting = [];
        private long _shown = Environment.TickCount64;

        public void Listed(CheckpointComparison comparison)
        {
            _rows = [.. comparison.Files.Select(f => new FileRow(f, utc => page.Local(source, utc), source.Card is not null, page.OnTicked))];
            var sorted = _rows.OrderBy(r => r.Path, PathNames.Comparer).ToArray();
            for (var i = 0; i < sorted.Length; i++)
            {
                sorted[i].Order = i;
            }

            Post(() => page.Take(sorted, comparison.Missing.Count));
        }

        public void Read(int index, FileSinceCheckpoint file)
        {
            _waiting.Add((_rows![index], file));
            if (Environment.TickCount64 - _shown >= Between.TotalMilliseconds)
            {
                var results = _waiting;
                (_waiting, _shown) = ([], Environment.TickCount64);
                Post(() => page.Take(results));
            }
        }

        /// <summary>Lists the files when it ended before they were listed.</summary>
        public void Prepare(CheckpointComparison comparison)
        {
            if (_rows is null && comparison.Files.Count > 0)
            {
                Listed(comparison);
            }
        }

        public void Finish(CheckpointComparison comparison) =>
            page.Take(comparison.Files.Select((file, i) => (_rows![i], file)));

        private void Post(Action action) => page.Post(() =>
        {
            if (!stop.IsCancellationRequested)
            {
                action();
            }
        });
    }
}
