namespace BackSync.Core;

/// <content>What the history gets to know of a task (R-HLT-002).</content>
public sealed partial class StoredTask
{
    private readonly HistoryLog? _history;

    private HistoryRun Begin(HistoryKind kind, SyncTask task, Link link) =>
        _history?.Begin(EntryOf(kind, task, link)) ?? HistoryRun.None;

    /// <summary>Notes an answer of the user.</summary>
    /// <param name="files">How many files it was about.</param>
    private void Note(HistoryKind kind, Guid linkId, int files, string? answer = null)
    {
        if (_history is not null && Task is var task && task.Links.FirstOrDefault(l => l.Id == linkId) is { } link)
        {
            _history.Add(EntryOf(kind, task, link) with { Asked = files, Answer = answer });
        }
    }

    private RunResult PutBack(SyncTask task, Link link, LargeChange change, Func<HistoryRun, RunResult> act)
    {
        var entry = EntryOf(HistoryKind.PutBack, task, link);
        var notes = _history?.Begin(change.Arose == Side.A ? entry with { From = entry.To, To = entry.From } : entry) ?? HistoryRun.None;
        try
        {
            var result = act(notes);
            notes.End(result);
            return result;
        }
        catch
        {
            notes.Cut();
            throw;
        }
    }

    private HistoryEntry EntryOf(HistoryKind kind, SyncTask task, Link link) => new(0, kind, default)
    {
        TaskId = task.Id, LinkId = link.Id, Task = task.Name, Purpose = task.Purpose,
        From = _places.NameOf(task.SourceId), To = _places.NameOf(link.DestinationId),
    };
}
