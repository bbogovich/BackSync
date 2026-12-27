namespace BackSync.Core;

/// <summary>What a run would do for one destination.</summary>
/// <param name="Folder">As the run names it.</param>
/// <param name="Result">Null when an error ended the look.</param>
public sealed record DestinationPreview(Guid LinkId, string Folder, RunPreview? Result, Exception? Error = null)
{
    /// <summary>The folders for which the run would wait.</summary>
    public IReadOnlyList<AwayFolder> Away { get; init; } = [];
}

/// <content>What a run would do now (R-RUN-003), and what a run and a look at it start from.</content>
public sealed partial class StoredTask
{
    /// <summary>
    /// Looks what a run that the user starts now would do, for one destination after the other. Nothing is written or
    /// remembered, so it is no run and no answer. It reads in its turn and begins again when something else had to go
    /// first, because the folders may be others then.
    /// </summary>
    /// <param name="progress">Gets the files that are read because the folders were never matched.</param>
    /// <param name="waits">Told whether the look waits for its turn.</param>
    /// <returns>Empty for checkpoints, which have no preview; less than all destinations when the user stops it.</returns>
    public IReadOnlyList<DestinationPreview> Preview(
        IProgress<RunProgress>? progress, Action<bool>? waits, CancellationToken cancellationToken)
    {
        List<DestinationPreview> all = [];
        if (Task.Purpose == TaskPurpose.Checkpoint)
        {
            return all;
        }

        foreach (var id in Task.Links.Select(l => l.Id).ToList())
        {
            DestinationPreview? one = null;
            while (one is null)
            {
                var task = Task;
                if (task.Links.FirstOrDefault(l => l.Id == id) is not { } link)
                {
                    break;
                }

                try
                {
                    one = LookAt(task, link, progress, waits, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    one = new DestinationPreview(id, NameOf(link), new RunPreview(PreviewState.Stopped)); // while it waited
                }
                catch (Exception e)
                {
                    one = new DestinationPreview(id, NameOf(link), null, e);
                }
            }

            if (one is not null)
            {
                all.Add(one);
            }

            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }
        }

        return all;
    }

    /// <returns>Null when it gave way and is to begin again.</returns>
    private DestinationPreview? LookAt(
        SyncTask task, Link link, IProgress<RunProgress>? progress, Action<bool>? waits, CancellationToken cancellationToken)
    {
        var folder = NameOf(link);
        if (_places.Look(task.SourceId).Path is not { } original || _places.Look(link.DestinationId).Path is not { } destination)
        {
            return Away();
        }

        waits?.Invoke(true);
        using var request = _scheduler.AskToRead([original, destination]);
        using var turn = request.Take(cancellationToken);
        if (Task.Links.FirstOrDefault(l => l.Id == link.Id) != link
            || _places.Look(task.SourceId).Path != original || _places.Look(link.DestinationId).Path != destination)
        {
            return null; // it may have waited for hours
        }

        using var job = _work.Begin(original, destination);
        if (job is null)
        {
            return Away();
        }

        waits?.Invoke(false);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.NoNewFile, turn.GiveWay);
        var rule = RuleOf(task, Now);
        var agreed = _agreedLarge.GetValueOrDefault(link.Id);
        var preview = task.Purpose == TaskPurpose.Same
            ? _engine.PreviewSync(original, destination, _store, link.Id, rule, MatchOf(link, _ => { }), agreed, progress, stop.Token)
            : _engine.PreviewBackup(original, destination, _store, link.Id, rule, FirstOf(link, _ => { }), agreed, progress, stop.Token);
        if (preview.State == PreviewState.Away)
        {
            return Away();
        }

        if (preview.State != PreviewState.Stopped || cancellationToken.IsCancellationRequested)
        {
            return new DestinationPreview(link.Id, folder, preview);
        }

        return job.NoNewFile.IsCancellationRequested ? Away() : null;

        DestinationPreview Away() => new(link.Id, folder, new RunPreview(PreviewState.Away))
        {
            Away = FindAway(Seen(task.SourceId), folder, Seen(link.DestinationId)),
        };

        PlaceFound Seen(Guid place)
        {
            var found = _places.Look(place);
            return found.Path is { } path && _work.Refuses(path) ? found with { State = PlaceState.Away } : found;
        }
    }

    private static SetAsideRule RuleOf(SyncTask task, DateTime started) => new(task.Id, task.Name, started, task.KeepDays);

    private SyncMatch MatchOf(Link link, Action<bool> setMatched) =>
        new(link.Matched, _places.NameOf(link.DestinationId), _answers.GetValueOrDefault(link.Id), setMatched);

    /// <summary>Null when the backup has been matched, so that nothing is asked about the first run.</summary>
    private FirstMatch? FirstOf(Link link, Action<bool> setMatched) =>
        link.Matched ? null : new FirstMatch(_agreed.GetValueOrDefault(link.Id), () => setMatched(true));
}
