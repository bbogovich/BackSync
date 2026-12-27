using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>Installs or updates BackSync (DLG-SET-03), or removes it (DLG-SET-04).</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class ProgramViewModel : INotifyPropertyChanged
{
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly Installer _installer;
    private readonly bool _isRemoval;
    private readonly string _version;
    private readonly string _folder;
    private readonly string _data;
    private readonly Func<StartState> _start;
    private readonly RelayCommand _action;
    private readonly RelayCommand _cancel;
    private Action? _stopCopying; // only while that is possible

    /// <param name="version">Of the program that runs.</param>
    /// <param name="folder">Where the installed program is, or would be.</param>
    /// <param name="data">Where settings and history are.</param>
    /// <param name="start">Whether it starts with Windows, once it is installed.</param>
    public ProgramViewModel(Installer installer, bool isRemoval, string version, string folder, string data, Func<StartState> start)
    {
        (_installer, _isRemoval, _version, _folder, _data, _start) = (installer, isRemoval, version, folder, data, start);
        _action = new RelayCommand(() => Working = ActAsync(), () => ActionText is not null && !IsWorking);
        _cancel = new RelayCommand(() => _stopCopying?.Invoke(), () => !IsWorking || _stopCopying is not null);
        if (isRemoval)
        {
            (Title, ActionText) = (Texts.RemoveTitle, Texts.RemoveNow);
            About = [Texts.RemoveNoBackups, Texts.RemoveKeeps, Texts.RemoveStops];
            (HasDataChoice, DataAbout) = (true, Texts.Format(Texts.RemoveDataAbout, data));
        }
        else
        {
            (Title, About, ActionText) = Offer(installer.Look());
        }

        CancelText = ActionText is null ? Texts.LoadClose : Texts.DriveCancel;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Something did not work, for the log.</summary>
    public event Action<Exception>? Failed;

    public string Title { get; private set; }

    /// <summary>What happens, and what came of it once it is done.</summary>
    public IReadOnlyList<string> About { get; private set; }

    public string? ActionText { get; private set; }

    public ICommand ActionCommand => _action;

    /// <summary>Whether it is asked what becomes of settings and history (DLG-SET-04.E2).</summary>
    public bool HasDataChoice { get; private set; }

    public bool DeletesData { get; set; }

    public string? DataAbout { get; private set; }

    /// <summary>What it does now, or null.</summary>
    public string? Progress { get; private set; }

    public bool IsWorking => Progress is not null;

    public string? Problem { get; private set; }

    public string CancelText { get; private set; }

    /// <summary>Stops the copying; what comes after it is not cut off.</summary>
    public ICommand CancelCommand => _cancel;

    public Task Working { get; private set; } = Task.CompletedTask;

    private (string Title, IReadOnlyList<string> About, string? Action) Offer(InstallOffer offer)
    {
        var installed = offer.Installed?.ToString() ?? "";
        return offer.Kind switch
        {
            InstallKind.Install =>
                (Texts.ProgramInstallTitle, [Texts.Format(Texts.ProgramInstallWhere, _version, _folder), Texts.ProgramInstallStart], Texts.ProgramInstall),
            InstallKind.Update =>
                (Texts.ProgramUpdateTitle,
                    [Texts.Format(Texts.ProgramUpdateKeeps, installed, _version), Texts.ProgramUpdateStops, Texts.ProgramUpdateFails], Texts.ProgramUpdate),
            InstallKind.Again when _installer.IsInPlace =>
                (Texts.Format(Texts.ProgramAgainTitle, _version), [Texts.ProgramAgainHere], null),
            InstallKind.Again =>
                (Texts.Format(Texts.ProgramAgainTitle, _version), [Texts.ProgramAgainAbout, Texts.ProgramUpdateStops], Texts.ProgramAgain),
            InstallKind.Newer =>
                (Texts.ProgramNewerTitle, [Texts.Format(Texts.ProgramNewerAbout, installed, _version)], null),
            _ => (Texts.ProgramIncompleteTitle, [Texts.ProgramIncompleteAbout], null),
        };
    }

    private async Task ActAsync()
    {
        if (!_action.CanExecute(null))
        {
            return;
        }

        Problem = null;
        InstallResult result;
        if (_isRemoval)
        {
            Say(Texts.RemoveWorking);
            var withData = DeletesData;
            result = await Task.Run(() => _installer.Remove(withData));
            ShowRemoved(result, withData);
        }
        else
        {
            using var copying = new CancellationTokenSource();
            _stopCopying = copying.Cancel;
            Say(Texts.ProgramCopying);
            result = await Task.Run(() => _installer.Install(new Steps(_context, OnCopied), copying.Token));
            _stopCopying = null;
            ShowInstalled(result);
        }

        Progress = null;
        Raise();
        if (result.Error is { } error and not OperationCanceledException)
        {
            Failed?.Invoke(error);
        }
    }

    private void ShowInstalled(InstallResult result)
    {
        if (result.Error is OperationCanceledException)
        {
            (About, CancelText) = ([Texts.ProgramCancelled], Texts.LoadClose);
        }
        else if (result.Outcome == InstallOutcome.Done)
        {
            List<string> about = [_start() == StartState.On ? Texts.ProgramDoneStarts : Texts.ProgramDoneStartsNot];
            if (!result.HasStarted)
            {
                about.Add(Texts.ProgramDoneNotOpened);
            }

            End(Texts.Format(Texts.ProgramDoneTitle, _version), about);
        }
        else
        {
            Problem = result.Outcome == InstallOutcome.StillRunning
                ? Texts.ProgramBusyProblem.Text : Texts.ProgramFailedProblem.With(_version, _folder);
        }
    }

    private void ShowRemoved(InstallResult result, bool withData)
    {
        if (result.Outcome != InstallOutcome.Done)
        {
            Problem = (result.Outcome == InstallOutcome.StillRunning ? Texts.ProgramBusyProblem : Texts.RemoveFailedProblem).Text;
            return;
        }

        List<string> about = [Texts.RemovedNoBackups];
        if (!result.IsDataKept)
        {
            about.Add(Texts.RemovedDataDeleted);
        }
        else if (withData)
        {
            Problem = Texts.RemoveDataProblem.With(_data);
        }
        else
        {
            about.Add(Texts.Format(Texts.RemovedDataKept, _data));
        }

        HasDataChoice = false;
        End(Texts.RemovedTitle, [.. about, Texts.Format(Texts.RemovedFolder, _folder)]);
    }

    private void End(string title, IReadOnlyList<string> about) =>
        (Title, About, ActionText, CancelText) = (title, about, null, Texts.LoadClose);

    /// <summary>All files are copied: now the running BackSync is stopped, and that is not cut off.</summary>
    private void OnCopied()
    {
        if (_stopCopying is not null)
        {
            _stopCopying = null;
            Say(Texts.ProgramStopping);
        }
    }

    private void Say(string progress)
    {
        Progress = progress;
        Raise();
    }

    private void Raise()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
        _action.RaiseCanExecuteChanged();
        _cancel.RaiseCanExecuteChanged();
    }

    private sealed class Steps(SynchronizationContext? context, Action copied) : IProgress<double>
    {
        public void Report(double value)
        {
            if (value >= 1)
            {
                context.Do(copied);
            }
        }
    }
}
