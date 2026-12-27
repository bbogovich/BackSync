using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>The dialog that shows what a run would do, before anything is changed (DLG-TASK-01).</summary>
/// <remarks>Make and use it on the thread of the user interface.</remarks>
public sealed class PreviewViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly TaskCard _card;
    private readonly CancellationTokenSource _cancel = new();
    private readonly RelayCommand _stop;
    private Dictionary<PreviewKind, IReadOnlyList<PreviewRow>> _rows = [];
    private IReadOnlyList<PreviewRow> _all = [];
    private bool _isClosed;

    /// <param name="look">Finds out what a run would do; it may take as long as a run needs to look at the folders.</param>
    public PreviewViewModel(
        TaskCard card, Func<IProgress<RunProgress>, Action<bool>, CancellationToken, IReadOnlyList<DestinationPreview>> look)
    {
        _card = card;
        _stop = new RelayCommand(Stop, () => IsWorking && !_cancel.IsCancellationRequested);
        Title = Texts.Format(Texts.PreviewTitle, card.Name);
        Progress = Texts.PreviewComparing;
        Working = LookAsync(look);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title { get; }

    /// <summary>S1.</summary>
    public bool IsWorking { get; private set; } = true;

    public string? Progress { get; private set; }

    public ICommand StopCommand => _stop;

    /// <summary>What a run would do for each destination (E1).</summary>
    public IReadOnlyList<PreviewPart> Parts { get; private set; } = [];

    /// <summary>That there is nothing to do (S2), or that the user has stopped it; otherwise null.</summary>
    public string? Note { get; private set; }

    /// <summary>The kinds that occur, each with its number (E2). Null while there is no list.</summary>
    public Choices<PreviewKind?>? Filters { get; private set; }

    public bool HasRows => _all.Count > 0;

    /// <summary>The list, in the order of the run (E2).</summary>
    public IReadOnlyList<PreviewRow> Rows => Filters?.Chosen?.Value is { } kind ? _rows[kind] : _all;

    /// <summary>For how long what is replaced and removed can be brought back; null when nothing is.</summary>
    public string? Kept { get; private set; }

    /// <summary>Whether there is "Do this now" (E3): not when a run would do and ask nothing.</summary>
    public bool CanRun { get; private set; }

    /// <summary>What went wrong, for the log.</summary>
    public IReadOnlyList<Exception> Errors { get; private set; } = [];

    /// <summary>Done when everything is known, or it was stopped.</summary>
    public Task Working { get; }

    /// <summary>
    /// Runs the task as "Update now" does (E3). The run looks at the folders again (R-RUN-003.C3), and asks what it has
    /// to ask: to have seen the list is no answer.
    /// </summary>
    public void Run()
    {
        if (CanRun && _card.UpdateCommand.CanExecute(null))
        {
            _card.UpdateCommand.Execute(null);
        }
    }

    /// <summary>Ends the look when the dialog is closed (I2).</summary>
    public void Dispose()
    {
        _isClosed = true;
        _cancel.Cancel(); // it is not disposed, because the look may still ask it
    }

    private void Stop()
    {
        _cancel.Cancel();
        Show();
    }

    private async Task LookAsync(Func<IProgress<RunProgress>, Action<bool>, CancellationToken, IReadOnlyList<DestinationPreview>> look)
    {
        var context = SynchronizationContext.Current;
        var (setup, original) = (_card.Setup, _card.OriginalFolder);
        var found = await Task.Run(() =>
        {
            try
            {
                var reading = new SteadyProgress(p => Tell(context, Texts.Format(Texts.PreviewReading, p.Done, p.Total)), _card.Time);
                return Prepare(
                    look(reading, waits => Tell(context, waits ? Texts.PreviewWaiting : Texts.PreviewComparing), _cancel.Token), setup, original);
            }
            catch (Exception e)
            {
                return new Found([PreviewPart.Failed(_card.Name)], [], [], [e]);
            }
        });
        Take(found, setup);
    }

    private static Found Prepare(IReadOnlyList<DestinationPreview> all, CardSetup setup, string original)
    {
        List<PreviewPart> parts = [];
        List<PreviewRow> rows = [];
        foreach (var one in all.Where(d => d.Result?.State != PreviewState.Stopped))
        {
            var (part, ofPart) = PreviewPart.Of(one, setup, original, all.Count > 1);
            parts.Add(part);
            rows.AddRange(ofPart);
        }

        return new Found(
            parts, rows, rows.GroupBy(r => r.Kind).ToDictionary(g => g.Key, IReadOnlyList<PreviewRow> (g) => [.. g]),
            [.. all.Select(d => d.Error).OfType<Exception>()]);
    }

    private void Take(Found found, CardSetup setup)
    {
        (IsWorking, Progress) = (false, null);
        (Parts, _all, _rows, Errors) = (found.Parts, found.All, found.ByKind, found.Errors);
        if (HasRows)
        {
            Filters = new Choices<PreviewKind?>(
                Show,
                [
                    (null, Numbered(Texts.PreviewAll, _all.Count), null),
                    .. Enum.GetValues<PreviewKind>().Where(_rows.ContainsKey)
                        .Select(k => ((PreviewKind?)k, Numbered(PreviewRow.NameOf(k), _rows[k].Count), (string?)null)),
                ]);
            Filters.Choose(null);
        }

        var isStopped = _cancel.IsCancellationRequested;
        CanRun = !isStopped && Parts.Any(p => p.DoesSomething);
        Note = isStopped ? Texts.PreviewStopped
            : CanRun ? Texts.PreviewMayDiffer
            : !Parts.All(p => p.IsKnown) ? null
            : HasRows ? Texts.PreviewNothing : Texts.PreviewAgree;
        Kept = _rows.ContainsKey(PreviewKind.Replace) || _rows.ContainsKey(PreviewKind.Remove)
            ? TaskTexts.Kept(setup.KeepDays, Texts.PreviewKept, Texts.KeptNot) : null;
        Show();

        static string Numbered(string text, int count) => $"{text} ({count:N0})";
    }

    private void Tell(SynchronizationContext? context, string text) => context.Do(() =>
    {
        if (IsWorking)
        {
            Progress = text;
            Show();
        }
    });

    private void Show()
    {
        if (!_isClosed)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
            _stop.RaiseCanExecuteChanged();
        }
    }

    private sealed record Found(
        IReadOnlyList<PreviewPart> Parts, IReadOnlyList<PreviewRow> All, Dictionary<PreviewKind, IReadOnlyList<PreviewRow>> ByKind,
        IReadOnlyList<Exception> Errors);
}
