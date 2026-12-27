using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A row that can be ticked, to be put back.</summary>
public interface ITicked
{
    bool IsTicked { get; set; }
}

/// <summary>A file that BackSync set aside, in the list "Recently removed" (SCR-REST-01.E6).</summary>
public sealed class RemovedRow : INotifyPropertyChanged, ITicked
{
    private readonly Action _ticked;
    private readonly string _key;

    internal RemovedRow(RemovedFile file, TimeProvider time, Action ticked)
    {
        (File, _ticked) = (file, ticked);
        Path = file.File.Path.Replace('/', '\\');
        _key = PathNames.Key(Path);
        Then = Texts.Format(Texts.RestoreVersion, TimeZoneInfo.ConvertTimeFromUtc(file.File.TimeUtc, time.LocalTimeZone), SizeText.Of(file.File.Size));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Path { get; }

    /// <summary>What to call the place that it is in.</summary>
    public string Place => File.Place;

    public string What => File.File.Reason == SetAsideReason.Removed ? Texts.RemovedRemoved : Texts.RemovedReplaced;

    /// <summary>When it was set aside, and its size.</summary>
    public string Then { get; }

    public string DaysLeft => File.DaysLeft == 1 ? Texts.RemovedDay : Texts.Format(Texts.RemovedDays, File.DaysLeft);

    public string Announcement => Texts.Format(Texts.RemovedRow, Path, Place, What, Then, DaysLeft);

    public bool IsTicked
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsTicked)));
                _ticked();
            }
        }
    }

    internal RemovedFile File { get; }

    internal bool Matches(string key) => _key.Contains(key, StringComparison.Ordinal);
}

/// <summary>"Recently removed": what BackSync replaced or removed in all places that are connected (SCR-REST-01.E6, R-RST-002.C6).</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class RemovedFilesViewModel : INotifyPropertyChanged
{
    private readonly IFileRestorer _files;
    private readonly RestoreActionViewModel _action;
    private readonly TimeProvider _time;
    private readonly RelayCommand _bringBack;
    private RemovedRow[]? _all;
    private bool _isFailed;
    private int _reads;

    internal RemovedFilesViewModel(IFileRestorer files, RestoreActionViewModel action, TimeProvider time)
    {
        (_files, _action, _time) = (files, action, time);
        _bringBack = new RelayCommand(BringBack, () => !_action.IsWorking && Ticked.Any());
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The files, the newest first.</summary>
    public IReadOnlyList<RemovedRow> Rows { get; private set; } = [];

    public string Search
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
    } = "";

    /// <summary>Why no file is listed, otherwise null.</summary>
    public string? NoRows => Rows.Count > 0 ? null
        : _isFailed ? Texts.RemovedUnreadable
        : _all is null ? Texts.RemovedReading
        : _all.Length > 0 ? Texts.Format(Texts.RestoreNoMatch, Search.Trim())
        : Texts.RemovedNone;

    /// <summary>How many files are ticked, otherwise null (A1).</summary>
    public string? TickedText => RestoreViewModel.TickedTextOf(Ticked.Count(), Ticked.Except(Rows).Count());

    public string BringBackText => RestoreViewModel.PutBackTextOf(Ticked.Count());

    public ICommand BringBackCommand => _bringBack;

    /// <summary>The last look, until it is done.</summary>
    public Task Working { get; private set; } = Task.CompletedTask;

    private IEnumerable<RemovedRow> Ticked => (_all ?? []).Where(r => r.IsTicked);

    internal void Read() => Working = ReadAsync();

    internal void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _bringBack.RaiseCanExecuteChanged();
    }

    private async Task ReadAsync()
    {
        var read = ++_reads;
        IReadOnlyList<RemovedFile>? found = null;
        try
        {
            found = await Task.Run(_files.Removed);
        }
        catch (Exception)
        {
            // told by NoRows
        }

        if (read == _reads)
        {
            _isFailed = found is null;
            _all = [.. (found ?? []).Select(f => new RemovedRow(f, _time, Show))];
            Filter();
        }
    }

    private void Filter()
    {
        var key = PathNames.Key(Search.Trim().Replace('/', '\\'));
        Rows = [.. (_all ?? []).Where(r => r.Matches(key))];
        Show();
    }

    /// <summary>Of two versions of a file the newer one comes last, and stays.</summary>
    private void BringBack()
    {
        RemovedFile[] files = [.. Ticked.Select(r => r.File).Reverse()];
        _action.Start((report, stop) => files.Select((file, i) =>
        {
            report(new RestoreProgress(i, files.Length, file.File.Path));
            return _files.BringBack(file, stop);
        }).TakeUntilEnded());
    }
}

internal static class RestoreResults
{
    /// <summary>After a stop no other file is begun.</summary>
    public static IEnumerable<RestoreResult> TakeUntilEnded(this IEnumerable<RestoreResult> results)
    {
        foreach (var result in results)
        {
            yield return result;
            if (result.Outcome == RestoreOutcome.Stopped)
            {
                yield break;
            }
        }
    }
}
