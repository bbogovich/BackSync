using System.Windows;
using BackSync.Core;
using BackSync.Presentation;

namespace BackSync;

public partial class App
{
    /// <summary>Opens what a notification was about, also when the window was closed (R-UI-002.C4).</summary>
    private void Open(Notification notification)
    {
        if (notification.About is DriveQuestion)
        {
            _question?.Activate();
            _ = AskAboutDrivesAsync(again: true);
        }
        else if (notification.Kind is NotificationKind.CanBeUnplugged or NotificationKind.NotChecked)
        {
            OpenPlaces();
        }
        else
        {
            _window!.BringToFront(); // the message of the backup is there, with its answer
            if (notification.About is SyncQuestion file)
            {
                _ = _home!.OpenFilesAsync(file);
            }
            else if (notification is { Kind: NotificationKind.Question, About: Guid link })
            {
                _home!.OpenQuestion(link);
            }
            else
            {
                _home!.BackCommand.Execute(null); // it is about Home, not about the page that was left open
            }
        }
    }

    private void AskWhenOpen()
    {
        if (IsWindowOpen)
        {
            _ = AskAboutDrivesAsync(again: false);
        }
    }

    private void OpenPlaces()
    {
        if (_placesWindow is null)
        {
            _placesWindow = new PlacesWindow(_places!);
            if (IsWindowOpen)
            {
                _placesWindow.Owner = _window; // otherwise it would be hidden with it
            }

            _placesWindow.Closed += (_, _) => _placesWindow = null;
            _placesWindow.Show();
            RefreshPlaces();
        }

        _placesWindow.Activate();
    }

    /// <summary>
    /// Asks what only the user can tell about the drives that are connected (DLG-PLACE-01, R-PLC-002.C4 to C6). With
    /// again it also asks what was left unanswered before. Without it nothing opens while the window is closed: the user is
    /// told beside the clock, and a click asks (R-UI-002.C4).
    /// </summary>
    private async Task AskAboutDrivesAsync(bool again)
    {
        if (_isAsking || _drives is not { } drives)
        {
            return;
        }

        _isAsking = true;
        try
        {
            var cancelled = new HashSet<string>();
            string? retry = null;
            var hasFailed = false;
            while (true)
            {
                var open = await Task.Run(drives.Questions);
                if (!again && !IsWindowOpen)
                {
                    var untold = open.Where(q => !_shown.Contains(q.Key)).ToList();
                    if (Notification.ForDrives(untold) is { } told)
                    {
                        _notifier?.Tell(told, [.. untold.Select(q => q.Key)]);
                    }

                    return;
                }

                if (open.FirstOrDefault(q => q.Key == retry || (!cancelled.Contains(q.Key) && (again || !_shown.Contains(q.Key))))
                    is not { } question)
                {
                    return;
                }

                _shown.Add(question.Key);
                var asked = new DriveDialogViewModel(question)
                {
                    Problem = hasFailed && question.Key == retry ? Texts.DriveProblem.With(question.Drive.Name) : null,
                };
                _question = new DriveDialog(asked);
                var isAnswered = Ask(_question);
                _question = null;
                if (!isAnswered)
                {
                    cancelled.Add(question.Key);
                    retry = null;
                    continue;
                }

                // Two alike are only looked for again.
                retry = question.Key;
                hasFailed = question.Kind == DriveQuestionKind.Unsure
                    && !await Task.Run(() => drives.Answer(question, asked.Answer, asked.Name, asked.OffSite));
                _watcher?.LookNow();
            }
        }
        catch (Exception e)
        {
            _log.Write("Asking about a drive failed.", e);
        }
        finally
        {
            _isAsking = false;
        }
    }

    /// <summary>Shows the dialog over the window, or alone when the window is hidden.</summary>
    private bool Ask(Window dialog)
    {
        if (IsWindowOpen)
        {
            dialog.Owner = _setupDialog is { IsVisible: true } ? _setupDialog : _window;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        return dialog.ShowDialog() == true;
    }

    /// <summary>Shows what a run would do; nothing is changed unless it is then started (DLG-TASK-01).</summary>
    private void ShowPreview(PreviewViewModel preview)
    {
        var runs = Ask(new PreviewDialog(preview));
        preview.Dispose();
        foreach (var error in preview.Errors)
        {
            _log.Write("Looking at what a run would do has failed.", error);
        }

        if (runs)
        {
            preview.Run();
        }
    }

    /// <summary>Asks about a large change. Whatever closes the dialog, only its two answers change anything (R-SAF-002.C4).</summary>
    private void AskAboutChange(LargeChangeViewModel change)
    {
        if (_changeDialog is not null)
        {
            _changeDialog.Activate(); // a notification can be clicked while the question is open
            return;
        }

        _changeDialog = new LargeChangeDialog(change);
        var isAnswered = Ask(_changeDialog);
        var putsBack = _changeDialog.PutsBack;
        _changeDialog = null;
        if (isAnswered)
        {
            _ = putsBack ? change.PutBackAsync() : change.ProceedAsync();
        }
    }

    /// <summary>Asks how two filled folders are to be matched. Closing it decides nothing (DLG-SETUP-04).</summary>
    private void AskAboutMatch(MatchViewModel match)
    {
        if (_matchDialog is not null)
        {
            _matchDialog.Activate();
            return;
        }

        _matchDialog = new MatchDialog(match);
        var isAnswered = Ask(_matchDialog);
        _matchDialog = null;
        if (isAnswered)
        {
            _ = match.ConfirmAsync();
        }
    }

    /// <summary>Asks about files with two versions. The answers are taken while the dialog is open (DLG-SAFE-01).</summary>
    private void AskAboutFiles(FileQuestionsViewModel files)
    {
        if (_filesDialog is not null)
        {
            _filesDialog.Activate();
            return;
        }

        _filesDialog = new FileQuestionsDialog(files);
        Ask(_filesDialog);
        _filesDialog = null;
    }

    private void AskToStop()
    {
        if (_stopDialog is not null)
        {
            _stopDialog.Activate(); // the menu can be opened while the question is
            return;
        }

        _stopDialog = new StopDialog();
        var stop = Ask(_stopDialog);
        _stopDialog = null;
        if (stop)
        {
            StopNow();
        }
    }

    /// <summary>In good order: no run begins any more, and one that works discards its unfinished copy (R-RUN-001.C3).</summary>
    private void StopNow()
    {
        _scheduler?.Hold();
        _home?.StopAndWait(StopLimit);
        Shutdown();
    }
}
