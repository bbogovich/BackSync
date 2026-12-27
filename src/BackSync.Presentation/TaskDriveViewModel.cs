using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>Adds a destination to a backup (SCR-TASK-01.E7, "Add another drive"). Nothing is written before "Add".</summary>
/// <remarks>Make and use it on the thread of the user interface; it looks at folders on others.</remarks>
public sealed class TaskDriveViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly TaskSetup _setup;
    private readonly StoredTask _stored;
    private readonly Func<DriveDialogViewModel, bool> _askDrive;
    private readonly Func<Task> _added;
    private readonly CancellationTokenSource _closed = new();
    private readonly Dictionary<Partition, NewDrive> _named = [];
    private readonly RelayCommand _add;
    private readonly HashSet<Partition> _refused = [];
    private CancellationTokenSource? _look;
    private bool _isAdding;

    /// <param name="added">Shows the task with its new destination, and closes this.</param>
    internal TaskDriveViewModel(TaskSetup setup, StoredTask stored, Func<DriveDialogViewModel, bool> askDrive, Func<Task> added, Action close)
    {
        (_setup, _stored, _askDrive, _added) = (setup, stored, askDrive, added);
        _add = new RelayCommand(() => _ = AddAsync(), () => Folder!.IsReady && !_isAdding);
        CancelCommand = new RelayCommand(close, () => !_isAdding);
        Folder = new SetupFolder(stored.Task.Purpose == TaskPurpose.Checkpoint ? Texts.SetupToCheckpoints : Texts.SetupToBackup, () => Looking = LookAsync(), _ => { }, NameDriveAsync);
        OffersRead = ReadOffersAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public SetupFolder Folder { get; }

    /// <summary>The places that are there, to choose from.</summary>
    public IReadOnlyList<PlaceOffer> Offers { get; private set; } = [];

    public Task OffersRead { get; }

    /// <summary>The last look at the chosen folder, until it is done.</summary>
    public Task Looking { get; private set; } = Task.CompletedTask;

    public string? BusyText { get; private set; }

    /// <summary>Why it could not be added although the folder is not to blame, or null.</summary>
    public string? Problem { get; private set; }

    public ICommand AddCommand => _add;

    public ICommand CancelCommand { get; }

    public void Dispose()
    {
        _closed.Cancel();
        _closed.Dispose();
    }

    public async Task AddAsync()
    {
        if (!_add.CanExecute(null))
        {
            return;
        }

        (_isAdding, Problem) = (true, null);
        Show();
        try
        {
            var chosen = Folder.Chosen;
            var refusal = await Task.Run(() => _setup.Add(_stored, chosen));
            if (refusal is null)
            {
                await _added();
            }
            else if (refusal.Reason == PlaceRefusal.FileTooLarge)
            {
                await (Looking = LookAsync()); // it says which file
            }
            else
            {
                Folder.Refuse(FolderFinder.TextOf(refusal, chosen.Path));
            }
        }
        catch (Exception)
        {
            Problem = Texts.NotSavedProblem.Text;
        }
        finally
        {
            _isAdding = false;
            Show();
        }
    }

    private Task NameDriveAsync(SetupFolder folder)
    {
        if (folder.Unnamed is { } partition)
        {
            _refused.Remove(partition);
            return Looking = LookAsync();
        }

        return Task.CompletedTask;
    }

    /// <summary>A later look replaces one that is still going on.</summary>
    private async Task LookAsync()
    {
        _look?.Cancel();
        if (_closed.IsCancellationRequested)
        {
            return;
        }

        using var look = CancellationTokenSource.CreateLinkedTokenSource(_closed.Token);
        (_look, BusyText, Problem) = (look, Folder.Path.Length > 0 ? Texts.SetupLooking : null, null);
        Folder.BeginLook();
        Show();
        try
        {
            while (Folder.Path.Length > 0)
            {
                var (chosen, stop, named) = (Folder.Chosen, look.Token, _named.ToDictionary());
                var found = await Task.Run(() => Look(chosen, named, stop), stop);
                if (stop.IsCancellationRequested)
                {
                    return;
                }

                // It is asked for once; after that the user names it from the folder.
                if (found.Unnamed is { } partition && !_refused.Contains(partition))
                {
                    Ask(partition);
                    if (stop.IsCancellationRequested)
                    {
                        return;
                    }

                    continue;
                }

                Folder.Take(found);
                return;
            }
        }
        catch (OperationCanceledException)
        {
            // A later look tells about the folder, or this was closed.
        }
        catch (Exception)
        {
            Folder.Take(new(Folder.Chosen, Error: Texts.RefusedCannotOpenProblem.With(Folder.Path)));
        }
        finally
        {
            if (_look == look)
            {
                (_look, BusyText) = (null, null);
                Show();
            }
        }
    }

    private void Ask(Partition partition)
    {
        var dialog = new DriveDialogViewModel(partition);
        if (_askDrive(dialog))
        {
            _named[partition] = new NewDrive(dialog.Name.Trim(), dialog.OffSite);
        }
        else
        {
            _refused.Add(partition);
        }
    }

    /// <summary>Not for the thread of the user interface.</summary>
    private SetupFinding Look(ChosenFolder chosen, Dictionary<Partition, NewDrive> named, CancellationToken cancellationToken)
    {
        var task = _stored.Task;
        var (folder, refusal) = FolderFinder.Check(chosen, f => _setup.Check(task, f));
        var finding = FolderFinder.Find(_setup, folder, refusal, named.GetValueOrDefault);
        return finding.Error is null && _setup.TooLargeFor(_stored, finding.Folder, cancellationToken) is { } file
            ? finding with { Error = FolderFinder.TooLarge(finding.Place ?? $"“{finding.Folder.Path}”", file) }
            : finding;
    }

    private async Task ReadOffersAsync()
    {
        try
        {
            Offers = await Task.Run(_setup.Offers);
            Show();
        }
        catch (Exception)
        {
            // Every folder can still be chosen by its path.
        }
    }

    private void Show()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _add.RaiseCanExecuteChanged();
    }
}
