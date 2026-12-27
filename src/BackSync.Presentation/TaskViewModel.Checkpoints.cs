using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A checkpoint in the list on the page of its task (SCR-TASK-01.E6).</summary>
public sealed record CheckpointRow
{
    internal CheckpointRow(TaskCheckpoint checkpoint, DateTime taken, Action<CheckpointRow> open, Action<CheckpointRow> delete)
    {
        Checkpoint = checkpoint;
        Taken = Texts.Format(Texts.TaskOn, taken);
        var files = LargeChangeViewModel.FilesOf(checkpoint.Checkpoint.FileCount);
        Files = checkpoint.Checkpoint.SkippedCount switch
        {
            0 => files,
            1 => Texts.Format(Texts.TaskCheckpointWithoutOne, files),
            var count => Texts.Format(Texts.TaskCheckpointWithoutMany, files, count),
        };
        OpenCommand = new RelayCommand(() => open(this), () => true);
        DeleteCommand = new RelayCommand(() => delete(this), () => true);
    }

    public TaskCheckpoint Checkpoint { get; }

    public string Taken { get; }

    /// <summary>How many files it has, and how many it lacks (R-CHK-001.C7).</summary>
    public string Files { get; }

    public string Size => SizeText.Of(Checkpoint.Checkpoint.TotalSize);

    public string Folder => Checkpoint.Folder;

    public ICommand OpenCommand { get; }

    public ICommand DeleteCommand { get; }

    public string OpenName => Texts.Format(Texts.TaskCheckpointOpenName, Taken);

    public string DeleteName => Texts.Format(Texts.TaskCheckpointDeleteName, Taken);

    /// <summary>The row as one sentence, for screen readers.</summary>
    public string Announcement => $"{Taken}, {Files}, {Size}, {Folder}";
}

/// <content>The checkpoints of the task (E6, I2).</content>
public sealed partial class TaskViewModel
{
    private readonly Action<string>? _openFolder;
    private readonly RelayCommand _deleteYes;
    private readonly RelayCommand _deleteNo;
    private CheckpointRow? _toDelete;
    private string _shownPlaces;
    private int _reads;
    private bool _isClosed;

    public bool HasCheckpointList => Card.Setup.IsCheckpoint;

    /// <summary>The finished checkpoints on the places that are connected, the newest first.</summary>
    public IReadOnlyList<CheckpointRow> Checkpoints { get; private set; } = [];

    /// <summary>Why the list is empty, otherwise null.</summary>
    public string? CheckpointsNote => !HasCheckpointList || Checkpoints.Count > 0 ? null
        : _isRead ? Texts.TaskCheckpointsNone : Texts.TaskCheckpointsReading;

    /// <summary>The last look for the checkpoints, until it is done.</summary>
    public Task Reading { get; private set; }

    /// <summary>I2: asked before a checkpoint is deleted; it names the date. Null while nothing is asked.</summary>
    public string? DeleteQuestion => _toDelete is { } row ? Texts.Format(Texts.TaskCheckpointQuestion, row.Taken, row.Folder) : null;

    public ICommand DeleteCheckpointCommand => _deleteYes;

    public ICommand KeepCheckpointCommand => _deleteNo;

    /// <summary>What adding a drive means.</summary>
    public string AddDriveAbout => Card.Setup.IsCheckpoint ? Texts.TaskCheckpointsAddAbout : Texts.AddDriveAbout;

    private bool _isRead;

    /// <summary>Looks for the checkpoints on another thread. A later look replaces one that is still going on.</summary>
    public async Task ReadCheckpointsAsync()
    {
        if (!HasCheckpointList)
        {
            return;
        }

        var read = ++_reads;
        IReadOnlyList<TaskCheckpoint> found;
        try
        {
            found = await Task.Run(_stored.Checkpoints);
        }
        catch (Exception)
        {
            return; // what was shown stays; the card tells what is wrong
        }

        if (read != _reads || _isClosed)
        {
            return;
        }

        // Rows that stay are the same ones, because one can have the keyboard focus.
        Checkpoints = [.. found.Select(c => Checkpoints.FirstOrDefault(r => r.Checkpoint == c)
            ?? new CheckpointRow(c, Card.Local(c.Checkpoint.TakenUtc), Open, AskToDelete))];
        _isRead = true;
        Show();
    }

    /// <summary>Deletes the checkpoint that was asked about. Only this deletes a finished one (R-CHK-001.C8).</summary>
    public async Task DeleteCheckpointAsync()
    {
        if (_isBusy || _toDelete is not { } row)
        {
            return;
        }

        ProblemText? told = null;
        await DoAsync(async () =>
        {
            told = await Task.Run(() => _stored.DeleteCheckpoint(row.Checkpoint, CancellationToken.None)) switch
            {
                null => Texts.CheckpointAway,
                CheckpointRemoval.OthersLeft => Texts.CheckpointOthersLeft,
                CheckpointRemoval.Unfinished => Texts.CheckpointPartlyDeleted,
                _ => null,
            };
            _toDelete = null;
        });
        if (told is not null)
        {
            Problem = told.With(row.Taken, told == Texts.CheckpointAway ? row.Folder : row.Checkpoint.Path);
        }

        await (Reading = ReadCheckpointsAsync());
        Show();
    }

    private static DateTime? LastOf(LinkFacts? facts) =>
        facts?.LastRun is { Outcome: RunOutcome.CompleteWithSkips } last && facts.RemindDays is null ? last.EndedUtc : facts?.LastSuccessUtc;

    private void Open(CheckpointRow row) => _openFolder?.Invoke(row.Checkpoint.Path);

    private void AskToDelete(CheckpointRow? row)
    {
        if (!_isBusy)
        {
            CloseForms();
            _toDelete = null;
            Show(); // a question about another checkpoint is a new one, to which the focus goes again
            _toDelete = row;
            Show();
        }
    }

    /// <summary>The list can only be another one after a run, or when a place has come or gone.</summary>
    private void ReadCheckpointsWhenChanged()
    {
        if (HasCheckpointList && !IsRunning && PlacesNow() is var now && now != _shownPlaces)
        {
            _shownPlaces = now;
            Reading = ReadCheckpointsAsync();
        }
    }

    private string PlacesNow() => string.Join('|', Card.Backups.Select(b =>
        $"{b.Id} {b.Facts?.LastRun?.EndedUtc:O} {string.Join(',', b.Facts?.Away.Select(a => a.Folder) ?? [])}"));
}
