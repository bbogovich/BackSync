using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>What the page needs to put files back.</summary>
/// <param name="ChooseFolder">Asks for a folder, with this title; null when the user chose none.</param>
/// <param name="OpenCopy">Opens a copy of a file of a drive that this computer does not know; false when that failed.</param>
public sealed record Restoring(
    IFileRestorer Files, RestoreActionViewModel Action, Func<string, string?> ChooseFolder,
    Func<RestoreSource, CheckpointFile, CancellationToken, bool> OpenCopy);

/// <summary>The two lists of the page.</summary>
public enum RestoreSection
{
    Checkpoint,
    Removed,
}

/// <content>Putting files back (R-RST-002): the ticks, E5, E6 and "Look on a drive…".</content>
public sealed partial class RestoreViewModel
{
    private readonly Restoring? _restoring;
    private readonly TimeProvider _time;
    private readonly RelayCommand _putBack;
    private readonly RelayCommand _putElsewhere;
    private readonly RelayCommand _tickFolder;
    private readonly RelayCommand _tickListed;
    private readonly RelayCommand _untick;
    private readonly RelayCommand _lookOn;
    private List<CheckpointSource> _found = [];
    private IReadOnlyList<string> _alsoIn = [];
    private int _ticked;
    private int _tickedReplaces;
    private bool _isLooking;
    private bool _isTicking;

    /// <summary>What is being put back, and what came of it; null where nothing can be put back.</summary>
    public RestoreActionViewModel? Restoring => _restoring?.Action;

    /// <summary>"From a checkpoint" and "Recently removed" (E6).</summary>
    public Choices<RestoreSection>? Sections { get; }

    public bool IsRemovedShown => Sections?.Chosen?.Value == RestoreSection.Removed;

    public bool IsCheckpointShown => !IsRemovedShown;

    public RemovedFilesViewModel? Removed { get; }

    /// <summary>How many files are ticked, also those that are not listed now; null when none is (A1).</summary>
    public string? TickedText => TickedTextOf(_ticked, _ticked == 0 ? 0 : _ticked - Rows.Count(r => r.IsTicked));

    public string PutBackText => PutBackTextOf(_ticked);

    /// <summary>What putting the ticked files back will do, otherwise null (S5).</summary>
    public string? PutBackNote
    {
        get
        {
            if (!CanPutBack())
            {
                return null;
            }

            string?[] parts =
            [
                _tickedReplaces == 0 ? null : Texts.RestoreWillReplace,
                _alsoIn.Count == 0 ? null : Texts.Format(Texts.RestoreAlsoIn, string.Join(", ", _alsoIn)),
            ];
            var text = string.Join(' ', parts.Where(p => p is not null));
            return text.Length == 0 ? null : text;
        }
    }

    /// <summary>"Tick everything in “Lake”", the folder of the selected file (I2).</summary>
    public string TickFolderText => FolderOfSelected is { Length: > 0 } folder ? Texts.Format(Texts.RestoreTickFolder, folder) : Texts.RestoreTickNoFolder;

    /// <summary>What came of "Look on a drive…" when it found nothing, otherwise null.</summary>
    public string? LookNote { get; private set; }

    public ICommand PutBackCommand => _putBack;

    public ICommand PutElsewhereCommand => _putElsewhere;

    public ICommand TickFolderCommand => _tickFolder;

    public ICommand TickListedCommand => _tickListed;

    public ICommand UntickCommand => _untick;

    public ICommand LookOnCommand => _lookOn;

    private string? FolderOfSelected => Selected is { } row ? row.Path[..Math.Max(0, row.Path.LastIndexOf('\\'))] : null;

    internal static string PutBackTextOf(int count) => count switch
    {
        0 => Texts.RestorePutBack,
        1 => Texts.RestorePutBackOne,
        _ => Texts.Format(Texts.RestorePutBackMany, count),
    };

    internal static string? TickedTextOf(int count, int hidden)
    {
        var text = count switch
        {
            0 => null,
            1 => Texts.RestoreTickedOne,
            _ => Texts.Format(Texts.RestoreTickedMany, count),
        };
        return text is null || hidden == 0 ? text : $"{text} {Texts.Format(Texts.RestoreTickedHidden, hidden)}";
    }

    private DateTime Local(CheckpointSource source, DateTime utc) =>
        source.Card?.Local(utc) ?? TimeZoneInfo.ConvertTimeFromUtc(utc, _time.LocalTimeZone);

    private bool CanPutElsewhere() =>
        _ticked > 0 && Restoring?.IsWorking == false && _compared is { } checkpoint && Folders.Chosen?.Value.From?.Invoke(checkpoint) is not null;

    /// <summary>While the old place is away, or is not known here, files go to another folder only (S4).</summary>
    private bool CanPutBack() =>
        CanPutElsewhere() && Folders.Chosen?.Value.Original is not null && _state != ComparisonState.OriginalAway;

    private void Put(RestoreTarget? target)
    {
        if (target is null || !CanPutElsewhere() || _restoring is not { } restoring
            || Folders.Chosen?.Value.From?.Invoke(_compared!) is not { } source)
        {
            return;
        }

        CheckpointFile[] files = [.. _all!.Where(r => r.IsTicked).Select(r => r.File.Then)];
        restoring.Action.Start((report, stop) => [restoring.Files.PutBack(source, files, target, report, stop)]);
        Show();
    }

    private void PutElsewhere()
    {
        if (_restoring?.ChooseFolder(Texts.RestoreChooseTarget) is { } folder)
        {
            Put(new RestoreTarget(folder));
        }
    }

    private void TickFolder()
    {
        var folder = PathNames.Key(FolderOfSelected + "\\");
        Tick((_all ?? []).Where(r => PathNames.Key(r.Path).StartsWith(folder, StringComparison.Ordinal)), true);
    }

    private void Tick(IEnumerable<FileRow> rows, bool isTicked)
    {
        _isTicking = true;
        foreach (var row in rows)
        {
            row.IsTicked = isTicked;
        }

        _isTicking = false;
        OnTicked();
    }

    private void OnTicked()
    {
        if (!_isTicking)
        {
            CountTicked();
            Show();
        }
    }

    private void CountTicked()
    {
        _ticked = (_all ?? []).Count(r => r.IsTicked);
        _tickedReplaces = (_all ?? []).Count(r => r.IsTicked && r.File.Now is not null);
    }

    private void OnSection()
    {
        if (IsRemovedShown)
        {
            Removed!.Read();
        }

        Show();
    }

    private void OnRestoring(object? sender, PropertyChangedEventArgs e)
    {
        Show();
        Removed?.Show();
    }

    private void OnRestored()
    {
        if (Folders.Chosen is not null)
        {
            _ = CompareAgainAsync();
        }

        Removed?.Read();
    }

    /// <summary>Lists the checkpoints and backups of a drive that this computer does not know (R-RST-002.C5).</summary>
    private async Task LookOnAsync(string folder)
    {
        _isLooking = true;
        LookNote = Texts.RestoreLooking;
        Show();
        IReadOnlyList<RestoreSource>? found = null;
        var stop = _closed.Token;
        try
        {
            found = await Task.Run(() => _restoring!.Files.LookOn(folder, stop));
        }
        catch (Exception)
        {
            // told below
        }

        _isLooking = false;
        if (_isClosed)
        {
            return;
        }

        LookNote = found is { Count: > 0 } ? null : Texts.RestoreLookedNone.With(folder);
        if (found is { Count: > 0 })
        {
            List<CheckpointSource> sources = [.. found.GroupBy(f => (f.Root, f.Checkpoint?.TaskId)).Select(g => SourceOf([.. g]))];
            var names = sources.Select(s => s.Folder).ToHashSet();
            _found = [.. _found.Where(f => !names.Contains(f.Folder)), .. sources];
            Folders = new(OnFolder, _sources.Concat(_found).Select(s => (s, NameOf(s), (string?)null)));
            Folders.Choose(sources[0]);
            await Working;
        }

        Show();
    }

    private CheckpointSource SourceOf(IReadOnlyList<RestoreSource> found)
    {
        var (root, first) = (found[0].Root, found[0].Checkpoint);
        var all = found.ToDictionary(
            f => new TaskCheckpoint(Guid.Empty, root, root, f.Checkpoint ?? new Checkpoint(Guid.Empty, Guid.Empty, "", default, "", 0, 0, 0)));
        return new CheckpointSource(
            null, first is null ? root : $"{root} · {first.TaskName}", () => [.. all.Keys.OrderByDescending(c => c.Checkpoint.TakenUtc)], () => [],
            (checkpoint, _, _, stop) => _restoring!.Files.ContentsOf(all[checkpoint], stop) is { } contents
                ? new(checkpoint, ComparisonState.OriginalAway, [.. contents.Files.Select(f => new FileSinceCheckpoint(f, FileChange.Unknown))], contents.Skipped)
                : new(checkpoint, ComparisonState.CheckpointAway, [], []),
            (checkpoint, path, stop) => _all?.FirstOrDefault(r => r.File.Then.Path == path) is { } row
                && _restoring!.OpenCopy(all[checkpoint], row.File.Then, stop))
        {
            From = all.GetValueOrDefault, IsLive = first is null,
        };
    }
}
