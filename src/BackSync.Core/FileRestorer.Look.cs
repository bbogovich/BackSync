namespace BackSync.Core;

/// <content>What can be put back, and taking it back. Looking writes nothing.</content>
public sealed partial class FileRestorer
{
    private const int DeepestLook = 3;
    private const int MostFolders = 2000;

    /// <summary>
    /// Takes back what a restore did, the last file first (V1). What was changed since stays, and is named. What the
    /// restore had put there is set aside, so that this too can be undone.
    /// </summary>
    public RestoreResult Undo(RestoreResult done, CancellationToken cancellationToken) =>
        InTurn(null, done.Folder, new SetAsideRule(Guid.Empty, "", Now, 0).ForPuttingBack(), s => s.Undo(done),
            HistoryKind.Undo, "", hasList: false, cancellationToken);

    /// <summary>The files set aside in all present places, newest first, with the days that they stay (C6).</summary>
    public IReadOnlyList<RemovedFile> Removed()
    {
        var keepDays = _store.GetTasks().ToDictionary(t => t.Id, t => t.KeepDays);
        List<RemovedFile> found = [];
        foreach (var place in _store.GetPlaces())
        {
            try
            {
                if (_places.Look(place.Id).Path is not { } root)
                {
                    continue;
                }

                using var job = work.Begin(root);
                if (job is null)
                {
                    continue;
                }

                found.AddRange(_mover.SetAside.List(root).Select(
                    f => new RemovedFile(place.Id, _places.NameOf(place.Id), root, f, DaysLeft(f))));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // It has just gone away.
            }
        }

        return [.. found.OrderByDescending(f => f.File.TimeUtc).ThenBy(f => f.File.Path, PathNames.Comparer)];

        int DaysLeft(SetAsideFile file)
        {
            int? now = keepDays.TryGetValue(file.TaskId, out var days) ? days : null;
            var end = file.TimeUtc.AddDays(SetAsideStore.DaysOf(file, now));
            return Math.Max(0, (int)Math.Ceiling((end - Now).TotalDays));
        }
    }

    /// <summary>
    /// Brings a file that was set aside back to its path. One that a backup set aside is copied to the original, because
    /// the next run would remove it from the backup again.
    /// </summary>
    public RestoreResult BringBack(RemovedFile removed, CancellationToken cancellationToken)
    {
        var file = removed.File;
        var rule = new SetAsideRule(file.TaskId, file.TaskName, Now, 0).ForPuttingBack();
        var task = _store.GetTasks().FirstOrDefault(
            t => t.Id == file.TaskId && t.Purpose == TaskPurpose.Backup && t.Links.Any(l => l.DestinationId == removed.PlaceId));
        if (task is null)
        {
            return InTurn(null, new RestoreTarget(removed.Root, removed.PlaceId), rule, s => s.BringBack(file),
                HistoryKind.Restore, file.TaskName, hasList: false, cancellationToken);
        }

        return InTurn(
            () => _places.Look(removed.PlaceId).Path is { } root && Directory.Exists(SetAsideStore.FolderOf(root, file.Folder))
                ? SetAsideStore.FolderOf(root, file.Folder)
                : null,
            new RestoreTarget(_places.Look(task.SourceId).Path ?? "", task.SourceId), rule,
            s => s.PutBack([new CheckpointFile(file.Path, file.Size, file.TimeUtc, "")], null),
            HistoryKind.Restore, file.TaskName, hasList: false, cancellationToken);
    }

    /// <summary>
    /// The checkpoints and the backups in a folder that this computer need not know, a few folders deep (C5). It is only
    /// read: nothing there is marked, remembered or cleaned up.
    /// </summary>
    public static IReadOnlyList<RestoreSource> LookOn(string folder, CancellationToken cancellationToken)
    {
        List<RestoreSource> found = [];
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);

        // The user may have chosen a folder in the middle of one.
        for (var above = Path.GetDirectoryName(folder); above is not null; above = Path.GetDirectoryName(above))
        {
            Look(above);
        }

        Queue<(string Folder, int Depth)> next = new([(folder, 0)]);
        while (next.TryDequeue(out var one) && seen.Count < MostFolders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Look(one.Folder) || one.Depth == DeepestLook)
            {
                continue;
            }

            foreach (var child in Children(one.Folder))
            {
                next.Enqueue((child, one.Depth + 1));
            }
        }

        return found;

        // Whether the folder is a backup, whose own folders are not looked at.
        bool Look(string root)
        {
            if (!seen.Add(root))
            {
                return false;
            }

            try
            {
                found.AddRange(CheckpointStore.ListAll(root).Select(c => new RestoreSource(root, c)));
                if (Marker.Place.ReadIn(root) is { } id
                    && Directory.EnumerateFileSystemEntries(root).Any(e => !LeaveOutRules.Standard.LeavesOutName(Path.GetFileName(e))))
                {
                    found.Add(new RestoreSource(root, null, MarkerId: id));
                    return true;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Not every folder of a drive may be read.
            }

            return false;
        }

        static List<string> Children(string parent)
        {
            try
            {
                return
                [
                    .. new DirectoryInfo(parent).EnumerateDirectories()
                        .Where(d => d.LinkTarget is null && !d.Attributes.HasFlag(FileAttributes.System) && !LeaveOutRules.Standard.LeavesOutName(d.Name))
                        .Select(d => d.FullName).Order(StringComparer.OrdinalIgnoreCase),
                ];
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }
    }

    IReadOnlyList<RestoreSource> IFileRestorer.LookOn(string folder, CancellationToken cancellationToken) => LookOn(folder, cancellationToken);

    /// <summary>
    /// The files that can be put back from it; null when it is not there or its list cannot be read. A backup has no list,
    /// so its files have no fingerprint: whether they are still what was copied once is not known.
    /// </summary>
    public CheckpointContents? ContentsOf(RestoreSource source, CancellationToken cancellationToken)
    {
        try
        {
            if (RootOf(source) is not { } root)
            {
                return null;
            }

            if (source.Checkpoint is { } checkpoint)
            {
                var home = source.PlaceId is { } place ? _places.Look(place).Path : source.Root;
                return home is null ? null : checkpoints.Read(home, checkpoint);
            }

            var scan = scanner.Scan(root, cancellationToken);
            return !scan.IsPresent ? null
                : new CheckpointContents(
                    [.. scan.Entries.Where(e => !e.IsFolder).Select(e => new CheckpointFile(e.Path, e.Size, e.ModifiedUtc, ""))], scan.Skipped);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The names of the places to which a two-way sync will carry on what is put there (SCR-REST-01.S5).</summary>
    public IReadOnlyList<string> AlsoIn(RestoreTarget target)
    {
        if (RootOf(target) is not { } to)
        {
            return [];
        }

        return
        [
            .. from task in _store.GetTasks()
               where task.Purpose == TaskPurpose.Same
               let all = (Guid[])[task.SourceId, .. task.Links.Select(l => l.DestinationId)]
               let own = all.Where(id => _places.Look(id).Path is { } path && Partition.Below(path, to) is not null).ToList()
               where own.Count > 0
               from id in all.Except(own)
               select _places.NameOf(id),
        ];
    }
}
