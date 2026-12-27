using System.Globalization;

namespace BackSync.Core;

/// <content>One check, from when the user starts it or lets it go on until it ends.</content>
public sealed partial class DriveChecker
{
    // Of what was done in this time a power cut loses the knowledge; it is read again then.
    private static readonly TimeSpan ToSave = TimeSpan.FromSeconds(5);

    // As long as when a drive is let go (R-PLC-004.C1).
    private static readonly TimeSpan ForTheFile = TimeSpan.FromSeconds(10);

    // After every path.
    private const string AllRead = "\uFFFF";

    private enum Verdict
    {
        Fine,
        Unjudged,
        Damaged,
        DriveGone,
    }

    /// <summary>A backup or a checkpoint. Later ones have later keys, so a check that goes on comes to them too.</summary>
    /// <param name="Root">Where the place of the copy is now; null when only the drive is there.</param>
    /// <param name="Folder">Of the checkpoint, below the root; empty for a backup.</param>
    private sealed record Part(string Key, Copy Copy, string? Root, string Folder, Checkpoint? Checkpoint)
    {
        public Guid Id => Checkpoint?.Id ?? Copy.Link.Id;
    }

    /// <param name="Known">For a backup.</param>
    private sealed record Item(string Key, string Path, long Size, string? Hash, BaselineEntry? Known);

    private sealed class Session(DriveChecker owner, Target target, Action<CheckProgress>? progress, CancellationToken cancellationToken)
    {
        private readonly List<DamagedCopy> _found = []; // since it was saved last
        private readonly List<FoundHash> _hashes = [];
        private readonly List<HistoryItem> _named = [];
        private readonly HashSet<string> _folders = [];
        private readonly LeaveOutRules _leaveOut = owner.Scanner.LeaveOut;
        private DriveCheck _check = new(target.Id);
        private HistoryRun? _notes;
        private DateTime _savedUtc;
        private int _files; // of this session, for the history
        private int _unjudged;
        private (string Part, string Path)? _givenUp;

        public CheckOutcome Go()
        {
            CheckOutcome? outcome = null;
            try
            {
                while (outcome is null)
                {
                    outcome = InTurn();
                }

                return outcome.Value;
            }
            catch (OperationCanceledException)
            {
                outcome = CheckOutcome.Stopped; // while it waited
                return outcome.Value;
            }
            finally
            {
                End(outcome);
            }
        }

        /// <returns>Null when it gave way and is to ask again.</returns>
        private CheckOutcome? InTurn()
        {
            if (owner.RootOf(target) is not { } root)
            {
                return CheckOutcome.Away;
            }

            Report(isWaiting: true);
            using var request = owner.Scheduler.AskToRead(target.Shared, root);
            using var turn = request.Take(cancellationToken);
            if (owner.RootOf(target) != root)
            {
                return CheckOutcome.Away; // it may have waited for hours
            }

            using var job = owner.Work.Begin(root);
            if (job is null)
            {
                return CheckOutcome.LetGo;
            }

            Begin();
            using var late = new CancellationTokenSource(Timeout.InfiniteTimeSpan, owner.Time);
            using var giveWay = turn.GiveWay.Register(() => late.CancelAfter(ForTheFile));
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now);
            using var stopOrLate = CancellationTokenSource.CreateLinkedTokenSource(stop.Token, late.Token);

            var parts = Parts().Where(p => string.CompareOrdinal(p.Key, _check.Part) >= 0).ToList();
            Count(parts);
            var hasRead = false;
            foreach (var part in parts)
            {
                if (part.Key != _check.Part)
                {
                    _check = _check with { Part = part.Key, Path = "" };
                }

                if (_check.Path == AllRead)
                {
                    continue;
                }

                if (ItemsOf(part) is not { } items)
                {
                    return CheckOutcome.Away;
                }

                var source = part.Checkpoint is null ? owner.Places.Look(part.Copy.Task.SourceId).Path : null;
                foreach (var item in items.Where(i => string.CompareOrdinal(i.Key, _check.Path) > 0))
                {
                    // Each turn reads one file at least, so that a check is not held up for ever.
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return CheckOutcome.Stopped;
                    }

                    if (job.NoNewFile.IsCancellationRequested)
                    {
                        return CheckOutcome.LetGo;
                    }

                    if (hasRead && turn.GiveWay.IsCancellationRequested)
                    {
                        return null;
                    }

                    // What was given up once is read to its end, or a large file would never be.
                    var isLast = _givenUp == (part.Key, item.Key);
                    try
                    {
                        var (verdict, reason) = Judge(part, item, source, isLast ? stop.Token : stopOrLate.Token);
                        if (verdict == Verdict.DriveGone)
                        {
                            return CheckOutcome.Away;
                        }

                        Note(part, item, verdict, reason);
                        hasRead = true;
                    }
                    catch (OperationCanceledException)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            return CheckOutcome.Stopped;
                        }

                        if (job.Now.IsCancellationRequested)
                        {
                            return CheckOutcome.LetGo;
                        }

                        _givenUp = (part.Key, item.Key);
                        return null;
                    }
                }

                _check = _check with { Path = AllRead };
            }

            var ended = owner.Now;
            Save();
            _check = _check with
            {
                StartedUtc = null, Part = "", Path = "", Last = new CheckDone(
                    _check.StartedUtc!.Value, ended, _check.Files, _check.Bytes, owner.Checks.GetDamaged(target.Id).Count, _check.Unjudged),
            };
            Save();
            return CheckOutcome.Complete;
        }

        private void Begin()
        {
            if (_notes is not null)
            {
                return;
            }

            _check = owner.Checks.GetChecks().FirstOrDefault(c => c.Target == target.Id) ?? _check;
            if (_check.StartedUtc is null)
            {
                _check = new DriveCheck(target.Id) { StartedUtc = owner.Now, Last = _check.Last, RemindedUtc = _check.RemindedUtc };
                Save();
            }

            _savedUtc = owner.Now;
            _notes = owner.History?.Begin(new HistoryEntry(0, HistoryKind.Check, default) { To = target.Name }) ?? HistoryRun.None;
        }

        private void End(CheckOutcome? outcome)
        {
            if (_notes is null)
            {
                return;
            }

            if (outcome is not null && outcome != CheckOutcome.Complete)
            {
                Save();
            }

            if (outcome is null)
            {
                _notes.Cut();
            }
            else
            {
                _notes.End(new HistoryEnd(default, outcome != CheckOutcome.Complete ? RunOutcome.Stopped
                    : _named.Count + _unjudged > 0 ? RunOutcome.CompleteWithSkips : RunOutcome.Complete)
                {
                    Copied = _files, Asked = _unjudged, Left = _named,
                });
            }
        }

        private void Save()
        {
            owner.Checks.SaveCheck(_check, _found, _hashes);
            _found.Clear();
            _hashes.Clear();
            _savedUtc = owner.Now;
        }

        private void Report(bool isWaiting, long within = 0) => progress?.Invoke(new CheckProgress(
            _check.Files + _check.Unjudged, _check.Bytes + within, _check.TotalFiles, _check.TotalBytes, isWaiting));

        /// <summary>The backups and checkpoints on the drive, the oldest first.</summary>
        private List<Part> Parts()
        {
            var found = target.Links.Select(l => (Copy: l, Root: owner.Places.Look(l.Place.Id))).ToList();
            var parts = found.Where(f => f.Copy.Task.Purpose == TaskPurpose.Backup || (f.Root.Path is null && f.Copy.Link.LastSuccessUtc is not null))
                .Select(f => new Part(KeyOf(f.Copy.Link.CreatedUtc, f.Copy.Link.Id), f.Copy, f.Root.Path, "", null)).ToList();
            parts.AddRange(found.Where(f => f.Copy.Task.Purpose == TaskPurpose.Checkpoint && f.Root.Path is not null)
                .SelectMany(f => CheckpointStore.ListAll(f.Root.Path!).Select(c => new Part(KeyOf(c.TakenUtc, c.Id), f.Copy, f.Root.Path, c.Folder, c)))
                .DistinctBy(p => p.Id));
            return [.. parts.OrderBy(p => p.Key, StringComparer.Ordinal)];
        }

        private static string KeyOf(DateTime utc, Guid id) => $"{utc.Ticks.ToString("D19", CultureInfo.InvariantCulture)} {id}";

        private void Count(List<Part> parts)
        {
            var (files, bytes) = (_check.Files + _check.Unjudged, _check.Bytes);
            foreach (var part in parts)
            {
                var from = part.Key == _check.Part ? _check.Path : "";
                if (from == AllRead)
                {
                    continue;
                }

                if (part.Checkpoint is { } checkpoint && from.Length == 0)
                {
                    (files, bytes) = (files + checkpoint.FileCount, bytes + checkpoint.TotalSize);
                    continue;
                }

                var left = part.Checkpoint is null ? OfBackup(part) : OfCheckpoint(part) ?? [];
                foreach (var item in left.Where(i => string.CompareOrdinal(i.Key, from) > 0))
                {
                    (files, bytes) = (files + 1, bytes + item.Size);
                }
            }

            _check = _check with { TotalFiles = files, TotalBytes = bytes };
            Report(isWaiting: false);
        }

        private List<Item> OfBackup(Part part) =>
        [
            .. owner.Store.GetBaseline(part.Copy.Link.Id).Where(e => !e.IsFolder)
                .Select(e => new Item(PathNames.Key(e.Path), e.Path, Math.Max(0, e.SizeB), e.Hash, e))
                .OrderBy(i => i.Key, StringComparer.Ordinal),
        ];

        private List<Item>? OfCheckpoint(Part part) =>
            owner.Checkpoints.Read(part.Root!, part.Checkpoint!)?.Files
                .Select(f => new Item(PathNames.Key(f.Path), f.Path, f.Size, f.Hash, null))
                .OrderBy(i => i.Key, StringComparer.Ordinal).ToList();

        /// <returns>Null when the drive has gone.</returns>
        private List<Item>? ItemsOf(Part part)
        {
            if (part.Checkpoint is null)
            {
                var items = part.Copy.Task.Purpose == TaskPurpose.Backup ? OfBackup(part) : [];
                if (part.Root is not null || (items.Count == 0 && part.Copy.Task.Purpose == TaskPurpose.Backup))
                {
                    return items;
                }

                // The drive is there, and its folder is not. One that cannot be used now is no damage.
                var state = owner.Places.Look(part.Copy.Place.Id).State;
                if (owner.RootOf(target) is null)
                {
                    return null;
                }

                if (state == PlaceState.Away)
                {
                    Name(part, "", DamageReason.FolderMissing);
                }
                else
                {
                    _check = _check with { Unjudged = _check.Unjudged + items.Count };
                    _unjudged += items.Count;
                }

                return [];
            }

            if (OfCheckpoint(part) is { } listed)
            {
                return listed;
            }

            if (!IsThere(part))
            {
                return null;
            }

            Name(part, "", DamageReason.ListUnreadable);
            return [];
        }

        private bool IsThere(Part part) => owner.Places.Look(part.Copy.Place.Id).Path == part.Root;

        private void Note(Part part, Item item, Verdict verdict, DamageReason reason)
        {
            var isJudged = verdict != Verdict.Unjudged;
            _check = _check with
            {
                Path = item.Key, Bytes = _check.Bytes + item.Size, Files = _check.Files + (isJudged ? 1 : 0),
                Unjudged = _check.Unjudged + (isJudged ? 0 : 1),
            };
            (_files, _unjudged) = (_files + (isJudged ? 1 : 0), _unjudged + (isJudged ? 0 : 1));
            if (verdict == Verdict.Damaged)
            {
                Name(part, item.Path, reason);
            }

            if (owner.Now - _savedUtc >= ToSave)
            {
                Save();
            }

            Report(isWaiting: false);
        }

        private void Name(Part part, string path, DamageReason reason)
        {
            var folder = part.Checkpoint is null ? Paths.NameOf(part.Root ?? part.Copy.Place.Location) : part.Folder;
            _found.Add(new DamagedCopy(
                part.Id, part.Checkpoint?.TaskName ?? part.Copy.Task.Name, part.Checkpoint?.TakenUtc, part.Folder, path, reason));
            _named.Add(new HistoryItem(path.Length == 0 ? folder : $"{folder}/{path}", FileAct.Skipped, Reason: reason.ToString()));
        }

        /// <summary>
        /// A copy is damaged only when nothing explains the difference: not a change by the user, which its size or time
        /// shows, not another program that writes to it, and not a drive that has gone.
        /// </summary>
        private (Verdict, DamageReason) Judge(Part part, Item item, string? source, CancellationToken token)
        {
            var root = part.Checkpoint is null ? part.Root! : Paths.Full(part.Root!, part.Folder);
            try
            {
                try
                {
                    return Compare(part, item, root, source, token);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException && e is not FileInUseException)
                {
                    // One failure of a cable or a network is no damage.
                    return IsThere(part) ? Compare(part, item, root, source, token) : (Verdict.DriveGone, default);
                }
            }
            catch (FileInUseException)
            {
                return (Verdict.Unjudged, default);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return IsThere(part) ? (Verdict.Damaged, DamageReason.Unreadable) : (Verdict.DriveGone, default);
            }
        }

        private (Verdict, DamageReason) Compare(Part part, Item item, string root, string? source, CancellationToken token)
        {
            (Verdict, DamageReason) Gone() => IsThere(part) ? (Verdict.Damaged, DamageReason.Missing) : (Verdict.DriveGone, default);

            if (item.Known is not { } known)
            {
                // Nothing may change a checkpoint, so whatever is not as in its list is damage.
                if (CheckpointStore.Locate(root, item.Path, _folders) is not { } full || !File.Exists(full))
                {
                    return Gone();
                }

                return new FileInfo(full).Length == item.Size && IsSame(Read(root, item.Path, token), item.Hash!)
                    ? (Verdict.Fine, default)
                    : (Verdict.Damaged, DamageReason.Different);
            }

            if (owner.Scanner.Find(root, item.Path) is not { } before)
            {
                // The copy of a file that is left out by now may be deleted by anyone who needs the room.
                return _leaveOut.LeavesOut(item.Path) && IsThere(part) ? (Verdict.Unjudged, default) : Gone();
            }

            if (!IsAsKnown(before, known.SizeB, known.TimeBUtc))
            {
                return (Verdict.Unjudged, default); // the next run replaces it (R-BAK-001.C5)
            }

            if (item.Hash is null)
            {
                return CompareWithOriginal(part, known, root, source, before, token);
            }

            var hash = Read(root, item.Path, token);
            return IsSame(hash, item.Hash) ? (Verdict.Fine, default)
                : IsUnchanged(root, before) ? (Verdict.Damaged, DamageReason.Different)
                : IsThere(part) ? (Verdict.Unjudged, default)
                : (Verdict.DriveGone, default);
        }

        /// <summary>C8: no SHA-256 is stored, so the original has to tell, as long as neither has changed.</summary>
        private (Verdict, DamageReason) CompareWithOriginal(
            Part part, BaselineEntry known, string root, string? source, FileEntry before, CancellationToken token)
        {
            var hash = Read(root, known.Path, token);
            if (!IsUnchanged(root, before))
            {
                return IsThere(part) ? (Verdict.Unjudged, default) : (Verdict.DriveGone, default);
            }

            if (source is null || owner.Work.Begin(source) is not { } job)
            {
                return (Verdict.Unjudged, default);
            }

            using (job)
            using (var stop = CancellationTokenSource.CreateLinkedTokenSource(token, job.Now))
            {
                try
                {
                    if (owner.Scanner.Find(source, known.Path) is not { } original || !IsAsKnown(original, known.SizeA, known.TimeAUtc))
                    {
                        return (Verdict.Unjudged, default);
                    }

                    var expected = FileMover.Hash(source, known.Path, null, stop.Token);
                    if (!IsUnchanged(source, original) || !IsUnchanged(root, before))
                    {
                        return (Verdict.Unjudged, default);
                    }

                    if (!IsSame(hash, expected))
                    {
                        return (Verdict.Damaged, DamageReason.DiffersFromOriginal);
                    }

                    _hashes.Add(new FoundHash(part.Id, known, hash));
                    return (Verdict.Fine, default);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    return (Verdict.Unjudged, default); // the drive with the original is let go
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    return (Verdict.Unjudged, default); // that says nothing about the copy
                }
            }
        }

        private string Read(string root, string path, CancellationToken token)
        {
            var within = 0L;
            return FileMover.Hash(root, path, count => Report(isWaiting: false, within += count), token);
        }

        private bool IsUnchanged(string root, FileEntry before) =>
            owner.Scanner.Find(root, before.Path) is { } now && now.IsSameFile(before);
    }

    private static bool IsSame(string hash, string expected) => hash.Equals(expected, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether it is a file with the size and time that the last run left.</summary>
    private static bool IsAsKnown(FileEntry file, long size, DateTime timeUtc) =>
        !file.IsFolder && (file.Attributes & (FolderScanner.OnlineOnly | FileAttributes.ReparsePoint)) == 0
        && file.Size == size && (file.ModifiedUtc - timeUtc).Duration() <= RestoreMarks.Tolerance;
}
