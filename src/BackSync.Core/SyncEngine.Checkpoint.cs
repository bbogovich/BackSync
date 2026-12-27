namespace BackSync.Core;

/// <content>Saves checkpoints (A-CHK-1, R-CHK-001).</content>
public sealed partial class SyncEngine
{
    // ERROR_HANDLE_DISK_FULL and ERROR_DISK_FULL, which a network drive reports although it does not tell its room.
    private const int HandleDiskFull = 0x27, DiskFull = 0x70;

    /// <summary>Copies every file of the original into a new dated folder of the place. No earlier checkpoint is touched.</summary>
    /// <param name="putsOff">
    /// Whether a file of this size waits for mains power. With one such file nothing is saved, and the result, which is
    /// <see cref="RunOutcome.NotStarted"/>, names them (R-CHK-002.C6).
    /// </param>
    /// <param name="noNewFile">Ends the run as well, but the current file is finished first (R-PLC-004.C1).</param>
    /// <remarks>
    /// Files that are in use or change meanwhile are skipped, and the list of the checkpoint names them (C7). A run that
    /// does not reach its end leaves an unfinished checkpoint, which the next run and
    /// <see cref="ICheckpoints.RemoveUnfinished"/> delete (C6).
    /// </remarks>
    public RunResult RunCheckpoint(
        string originalRoot, string placeRoot, ICheckpoints checkpoints, Guid taskId, string taskName,
        IProgress<RunProgress>? progress, Func<long, bool>? putsOff, CancellationToken cancellationToken,
        CancellationToken noNewFile = default)
    {
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, noNewFile);
        List<CheckpointFile> files = [];
        List<SkippedPath> skipped = [];
        try
        {
            StopIfGone(originalRoot, placeRoot);
            checkpoints.RemoveUnfinished(placeRoot, taskId, stopping.Token); // before the room is looked at
            var original = scanner.Scan(originalRoot, stopping.Token);
            StopIfGone(originalRoot, placeRoot);
            if (!original.IsPresent)
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []); // not a folder without files
            }

            var limit = LargestOn(placeRoot);
            var plan = BackupPlanner.Plan(original, new ScanResult(true, [], []), largest: limit);
            var copies = plan.Actions.Where(a => a.Kind == ActionKind.Copy).ToList();
            var left = copies.Sum(a => a.Size);
            if (room.RoomOn(placeRoot)?.MissingFor(left) is > 0 and var missing)
            {
                return new RunResult(RunOutcome.Failed, 0, 0, []) { MissingBytes = missing };
            }

            // It would lack them for good, so all of it waits for mains power. Once begun it is finished.
            List<SkippedPath> large = [.. copies.Where(a => putsOff?.Invoke(a.Size) == true)
                .Select(a => new SkippedPath(a.Path, SkipReason.SavesPower))];
            if (large.Count > 0)
            {
                return new RunResult(RunOutcome.NotStarted, 0, 0, large);
            }

            skipped.AddRange(plan.Skipped);
            var draft = checkpoints.Begin(
                placeRoot, taskId, taskName, _time.GetLocalNow(), [.. copies.Select(a => a.Path)]);
            foreach (var folder in plan.Actions.Where(a => a.Kind == ActionKind.CreateFolder))
            {
                stopping.Token.ThrowIfCancellationRequested();
                mover.CreateFolder(draft.Root, folder.Path);
            }

            var meter = new RunMeter(progress, copies.Count, left);
            foreach (var copy in copies)
            {
                stopping.Token.ThrowIfCancellationRequested();
                meter.Begin(copy.Path);
                var reason = Copy(draft, copy.Path, limit, meter);
                if (reason is not null)
                {
                    StopIfGone(originalRoot, placeRoot);
                    skipped.Add(new SkippedPath(copy.Path, reason.Value));
                }

                if (reason == SkipReason.NoRoom)
                {
                    // Most of it would be missing, so it is given up (F-CHK-1.AC5: no earlier one makes room for it).
                    draft.Discard();
                    return Result(RunOutcome.Failed) with
                    {
                        MissingBytes = room.RoomOn(placeRoot)?.MissingFor(left) is > 0 and var lacks ? lacks : left,
                    };
                }

                left -= copy.Size;
                meter.End(copy.Size);
            }

            if (files.Count == 0 && copies.Count > 0)
            {
                draft.Discard();
                return Result(RunOutcome.Failed);
            }

            foreach (var folder in plan.FolderTimes)
            {
                stopping.Token.ThrowIfCancellationRequested();
                SetFolderTime(draft.Root, folder.Path, folder.ModifiedUtc);
            }

            // Nothing tells a drive that has gone away from one whose folder is not there.
            StopIfGone(originalRoot, placeRoot);
            draft.Finish(new CheckpointContents(files, skipped));
        }
        catch (OperationCanceledException)
        {
            return Result(RunOutcome.Stopped);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The checkpoint itself could not be made or finished.
            return Result(scanner.IsPresent(originalRoot) && scanner.IsPresent(placeRoot) ? RunOutcome.Failed : RunOutcome.Stopped);
        }

        return Result(skipped.Count == 0 ? RunOutcome.Complete : RunOutcome.CompleteWithSkips);

        RunResult Result(RunOutcome outcome) => new(outcome, files.Count, 0, skipped);

        SkipReason? Copy(ICheckpointDraft draft, string path, long limit, RunMeter meter)
        {
            try
            {
                // As it is now, not as it was scanned: no later run would bring this checkpoint up to date.
                if (FileNow(path) is not { } now)
                {
                    return SkipReason.ChangedSince;
                }

                if (now.Size > limit)
                {
                    return SkipReason.TooLarge;
                }

                if (room.RoomOn(placeRoot)?.MissingFor(now.Size) > 0)
                {
                    return SkipReason.NoRoom;
                }

                var copied = mover.CopyFile(originalRoot, draft.Root, path, null, cancellationToken, null, meter.Copied);
                if (FileNow(path) is not { } after || after.Size != copied.Size || after.ModifiedUtc != copied.OriginalModifiedUtc)
                {
                    mover.RemoveFile(draft.Root, path, new SetAsideRule(taskId, taskName, _time.GetUtcNow().UtcDateTime, 0));
                    return SkipReason.ChangedSince;
                }

                draft.Protect(path);
                files.Add(new CheckpointFile(path, copied.Size, copied.OriginalModifiedUtc, copied.Hash));
                return null;
            }
            catch (FileInUseException)
            {
                return SkipReason.InUse;
            }
            catch (IOException e) when (OperatingSystem.IsWindows() && (e.HResult & 0xFFFF) is HandleDiskFull or DiskFull)
            {
                return SkipReason.NoRoom;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return SkipReason.CopyFailed;
            }
        }

        // A link or a file that is only online now is not read (R-SCN-001).
        FileEntry? FileNow(string path) =>
            scanner.Find(originalRoot, path) is { IsFolder: false } now
            && (now.Attributes & (FolderScanner.OnlineOnly | FileAttributes.ReparsePoint)) == 0
                ? now
                : null;

        void SetFolderTime(string root, string path, DateTime modifiedUtc)
        {
            try
            {
                mover.SetModified(root, path, true, modifiedUtc);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                StopIfGone(originalRoot, placeRoot); // otherwise only a date is lost
            }
        }
    }
}
