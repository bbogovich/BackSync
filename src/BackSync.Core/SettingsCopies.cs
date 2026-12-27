namespace BackSync.Core;

/// <summary>
/// Keeps a copy of the settings on each backup drive (R-DAT-001.C4). Each computer has a file of its own there, so an
/// old copy never replaces that of another computer.
/// </summary>
/// <param name="computer">What this computer is called, for the user to tell the copies apart.</param>
public sealed class SettingsCopies(
    IStore store, DriveRegistry drives, DriveWork work, ISettingsFiles files, TimeProvider time, string computer)
{
    private static readonly TimeSpan TryAgain = TimeSpan.FromHours(1);

    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Attempt> _attempts = [];

    /// <summary>A copy could not be written. It is tried again when the drive comes back, after a change, and every hour.</summary>
    public event Action<Exception>? Failed;

    /// <summary>
    /// Writes the copies that are missing or out of date. It is made to be called often: a drive whose copy is known to
    /// be right is not touched. Nothing is written while a drive is let go, or when it is not certain which drive it is.
    /// </summary>
    public void Look()
    {
        lock (_lock)
        {
            var targets = Targets();
            foreach (var gone in _attempts.Keys.Except(targets).ToList())
            {
                _attempts.Remove(gone);
            }

            if (targets.Count == 0)
            {
                return;
            }

            var copy = CopiedSettings.Of(store, OwnId(), computer, time.GetUtcNow().UtcDateTime);
            foreach (var drive in targets)
            {
                var content = copy.Content();
                if (_attempts.TryGetValue(drive, out var last) && last.Content == content
                    && (last.IsDone || time.GetUtcNow() - last.At < TryAgain))
                {
                    continue;
                }

                copy = TryWrite(drive, copy);
            }
        }
    }

    /// <summary>The drives with a backup of a task that are there.</summary>
    private HashSet<Guid> Targets()
    {
        var destinations = store.GetTasks().SelectMany(t => t.Links).Select(l => l.DestinationId).ToHashSet();
        return [.. store.GetPlaces().Where(p => destinations.Contains(p.Id)).Select(p => p.DriveId).OfType<Guid>()
            .Where(d => drives.Last(d).State == PlaceState.Present)];
    }

    /// <summary>Returns the copy as it was written; it may have got another identity.</summary>
    private CopiedSettings TryWrite(Guid drive, CopiedSettings copy)
    {
        if (drives.Last(drive).Root is not { } known)
        {
            return copy;
        }

        using var job = work.Begin(known);
        if (job is null || drives.Find(drive) is not { } root || root != known)
        {
            return copy;
        }

        try
        {
            copy = Write(root, copy);
            _attempts[drive] = new Attempt(copy.Content(), time.GetUtcNow(), true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _attempts[drive] = new Attempt(copy.Content(), time.GetUtcNow(), false);
            Failed?.Invoke(e);
        }

        return copy;
    }

    private CopiedSettings Write(string root, CopiedSettings copy)
    {
        if (files.Read(root).FirstOrDefault(f => f.ComputerId == copy.ComputerId) is { Text: { } text })
        {
            var (there, problem) = CopiedSettings.Read(text);
            if (problem == SettingsProblem.Newer)
            {
                return copy; // of a newer BackSync on this computer; it knows more
            }

            if (there?.Content() == copy.Content())
            {
                return copy;
            }

            // The settings were taken to another computer with all their files: from now on the two are told apart.
            if (there is not null && !there.Computer.Equals(copy.Computer, StringComparison.OrdinalIgnoreCase))
            {
                store.ChangeSettings(s => s with { ComputerId = Guid.NewGuid() });
                copy = copy with { ComputerId = store.GetSettings().ComputerId!.Value };
            }
        }

        files.Write(root, copy.ComputerId, copy.Write());
        return copy;
    }

    private Guid OwnId() => IdOf(store);

    /// <summary>The identity of this computer, which it gets when it is first needed.</summary>
    internal static Guid IdOf(IStore store)
    {
        if (store.GetSettings().ComputerId is not { } id)
        {
            store.ChangeSettings(s => s with { ComputerId = s.ComputerId ?? Guid.NewGuid() });
            id = store.GetSettings().ComputerId!.Value;
        }

        return id;
    }

    private sealed record Attempt(string Content, DateTimeOffset At, bool IsDone);
}
