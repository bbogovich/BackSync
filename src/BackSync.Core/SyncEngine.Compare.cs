namespace BackSync.Core;

/// <content>Compares a checkpoint with the original (R-RST-001). It only reads.</content>
public sealed partial class SyncEngine
{
    // The time step of FAT. A larger difference can still be the same file: daylight saving, or a copy made anew.
    private static readonly TimeSpan SameTime = TimeSpan.FromSeconds(2);

    /// <summary>Finds out what became of each file, and puts it in the list in place of what is there.</summary>
    /// <param name="files">The files of the checkpoint, all <see cref="FileChange.Unknown"/>.</param>
    /// <param name="listed">Told once everything is known that size and time tell. The rest is <see cref="FileChange.ToBeRead"/>.</param>
    /// <param name="read">Told the index of each file that was read after that.</param>
    /// <returns>Complete, Stopped or OriginalAway. A file that was not reached is unknown.</returns>
    public ComparisonState Compare(
        string originalRoot, FileSinceCheckpoint[] files, Action? listed, Action<int>? read, CancellationToken cancellationToken)
    {
        try
        {
            var scan = scanner.Scan(originalRoot, cancellationToken);
            if (!scan.IsPresent || !scanner.IsPresent(originalRoot))
            {
                return ComparisonState.OriginalAway; // what the scan did not find may be there all the same
            }

            var now = new OriginalNow(scan);
            for (var i = 0; i < files.Length; i++)
            {
                files[i] = now.Look(files[i].Then);
            }

            listed?.Invoke();
            for (var i = 0; i < files.Length; i++)
            {
                if (files[i].Change != FileChange.ToBeRead)
                {
                    continue;
                }

                files[i] = ReadNow(originalRoot, files[i], cancellationToken);
                if (files[i].Change == FileChange.Unknown && !scanner.IsPresent(originalRoot))
                {
                    return ComparisonState.OriginalAway;
                }

                read?.Invoke(i);
            }

            return ComparisonState.Complete;
        }
        catch (OperationCanceledException)
        {
            return ComparisonState.Stopped;
        }
        finally
        {
            for (var i = 0; i < files.Length; i++)
            {
                files[i] = files[i].Change == FileChange.ToBeRead ? files[i] with { Change = FileChange.Unknown } : files[i];
            }
        }
    }

    private FileSinceCheckpoint ReadNow(string originalRoot, FileSinceCheckpoint file, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (scanner.Find(originalRoot, file.Now!.Path) is not { IsFolder: false } now || now.Size != file.Now.Size)
            {
                return Unknown(SkipReason.ChangedSince);
            }

            if ((now.Attributes & (FolderScanner.OnlineOnly | FileAttributes.ReparsePoint)) != 0)
            {
                return Unknown(SkipReason.OnlineOnly); // since the scan; reading would fetch it
            }

            var isSame = string.Equals(
                mover.Hash(originalRoot, now.Path, cancellationToken), file.Then.Hash, StringComparison.OrdinalIgnoreCase);
            return file with { Change = isSame ? FileChange.Same : FileChange.Changed };
        }
        catch (FileInUseException)
        {
            return Unknown(SkipReason.InUse);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Unknown(SkipReason.Unreadable);
        }

        FileSinceCheckpoint Unknown(SkipReason reason) => file with { Change = FileChange.Unknown, Reason = reason };
    }

    /// <summary>Finds the files of a checkpoint in a scan of the original.</summary>
    private sealed class OriginalNow
    {
        private readonly Dictionary<string, FileEntry> _exact = new(StringComparer.Ordinal);
        private readonly Dictionary<string, FileEntry> _entries = new(PathNames.Comparer);
        private readonly Dictionary<string, SkipReason?> _unseen = new(PathNames.Comparer);

        public OriginalNow(ScanResult scan)
        {
            foreach (var entry in scan.Entries)
            {
                _exact[entry.Path] = entry;
                _entries.TryAdd(entry.Path, entry);
            }

            foreach (var path in scan.LeftOut)
            {
                _unseen[path] = null;
            }

            foreach (var skipped in scan.Skipped)
            {
                _unseen[skipped.Path] = skipped.Reason;
            }
        }

        public FileSinceCheckpoint Look(CheckpointFile then)
        {
            // The very name first: a folder can hold two that Windows takes for one.
            if ((_exact.GetValueOrDefault(then.Path) ?? _entries.GetValueOrDefault(then.Path)) is { IsFolder: false } now)
            {
                return new FileSinceCheckpoint(
                    then,
                    now.Size != then.Size ? FileChange.Changed
                        : (now.ModifiedUtc - then.ModifiedUtc).Duration() <= SameTime ? FileChange.Same : FileChange.ToBeRead,
                    now);
            }

            foreach (var path in Paths.Above(then.Path).Prepend(then.Path))
            {
                if (_unseen.TryGetValue(path, out var reason))
                {
                    return new FileSinceCheckpoint(then, FileChange.Unknown, null, reason);
                }
            }

            return new FileSinceCheckpoint(then, FileChange.Deleted);
        }
    }
}
