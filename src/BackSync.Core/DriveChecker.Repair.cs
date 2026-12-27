namespace BackSync.Core;

/// <content>"Copy them again" (R-HLT-003.C5), the only thing here that changes a backup.</content>
public sealed partial class DriveChecker
{
    public RepairResult CopyAgain(Guid target, Action<RestoreProgress>? progress, CancellationToken cancellationToken)
    {
        if (Targets().FirstOrDefault(t => t.Id == target) is not { } known)
        {
            return new RepairResult(CheckOutcome.Away, 0, []);
        }

        var damaged = StillDamaged(known).Where(d => d.MayBeCopied).ToList();
        var repair = new Repair(this, known, damaged.Count, progress, cancellationToken);
        var outcome = CheckOutcome.Complete;
        try
        {
            foreach (var copies in damaged.GroupBy(d => d.Part))
            {
                if (known.Links.FirstOrDefault(l => l.Link.Id == copies.Key) is { } link
                    && repair.InTurn(link, [.. copies]) is not CheckOutcome.Complete and var other)
                {
                    outcome = other;
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            outcome = CheckOutcome.Stopped; // while it waited
        }

        return repair.End(outcome);
    }

    private sealed class Repair(
        DriveChecker owner, Target target, int count, Action<RestoreProgress>? progress, CancellationToken cancellationToken)
    {
        private readonly List<NotRestored> _left = [];
        private HistoryRun? _notes;
        private int _copied;
        private int _done;

        public CheckOutcome InTurn(Copy copy, IReadOnlyList<DamagedCopy> damaged)
        {
            var (from, to) = (owner.Places.Look(copy.Task.SourceId).Path, owner.Places.Look(copy.Place.Id).Path);
            if (from is null || to is null)
            {
                return CheckOutcome.Away;
            }

            using var request = owner.Scheduler.Ask([from], [to]);
            using var turn = request.Take(cancellationToken);
            if (owner.Places.Look(copy.Task.SourceId).Path != from || owner.Places.Look(copy.Place.Id).Path != to)
            {
                return CheckOutcome.Away; // it may have waited for hours
            }

            using var job = owner.Work.Begin(from, to);
            if (job is null)
            {
                return CheckOutcome.LetGo;
            }

            _notes ??= owner.History?.Begin(new HistoryEntry(0, HistoryKind.Repair, default) { To = target.Name }) ?? HistoryRun.None;
            var rule = new SetAsideRule(copy.Task.Id, copy.Task.Name, owner.Now, copy.Task.KeepDays).AtLeastThirtyDays();
            var known = owner.Store.GetBaseline(copy.Link.Id).ToDictionary(e => e.Path, PathNames.Comparer);
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, job.Now);
            foreach (var one in damaged)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return CheckOutcome.Stopped;
                }

                if (job.NoNewFile.IsCancellationRequested)
                {
                    return CheckOutcome.LetGo;
                }

                progress?.Invoke(new RestoreProgress(_done++, count, one.Path));
                try
                {
                    if (CopyOne(copy.Link.Id, known.GetValueOrDefault(one.Path), from, to, rule, stop.Token) is { } reason)
                    {
                        _left.Add(new NotRestored(one.Path, reason));
                    }
                    else
                    {
                        owner.Checks.RemoveDamaged(target.Id, one);
                    }
                }
                catch (OperationCanceledException)
                {
                    return cancellationToken.IsCancellationRequested ? CheckOutcome.Stopped : CheckOutcome.LetGo;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    if (owner.Places.Look(copy.Place.Id).Path != to || owner.Places.Look(copy.Task.SourceId).Path != from)
                    {
                        return CheckOutcome.Away;
                    }

                    _left.Add(new NotRestored(one.Path, FileRestorer.ReasonOf(e)));
                }
            }

            return CheckOutcome.Complete;
        }

        public RepairResult End(CheckOutcome outcome)
        {
            _notes?.End(new HistoryEnd(default, outcome != CheckOutcome.Complete ? RunOutcome.Stopped
                : _left.Count > 0 ? RunOutcome.CompleteWithSkips : RunOutcome.Complete)
            {
                Copied = _copied, Left = [.. _left.Select(l => new HistoryItem(l.Path, FileAct.Skipped, Reason: l.Reason.ToString()))],
            });
            return new RepairResult(outcome, _copied, _left);
        }

        /// <returns>Why it is left as it is, or null when the copy is right now.</returns>
        private RestoreReason? CopyOne(
            Guid link, BaselineEntry? known, string from, string to, SetAsideRule rule, CancellationToken token)
        {
            if (known?.Hash is not { } expected)
            {
                return RestoreReason.ChangedSince;
            }

            var path = known.Path;
            var present = owner.Scanner.Find(to, path);
            if (present is not null)
            {
                if (!IsAsKnown(present, known.SizeB, known.TimeBUtc))
                {
                    return RestoreReason.ChangedSince; // the next run deals with it
                }

                if (IsRight(to, path, expected, token))
                {
                    return null;
                }
            }

            if (owner.Scanner.Find(from, path) is not { } original)
            {
                return RestoreReason.NotInCopy;
            }

            if ((original.Attributes & FolderScanner.OnlineOnly) != 0)
            {
                return RestoreReason.OnlineOnly;
            }

            if (!IsAsKnown(original, known.SizeA, known.TimeAUtc))
            {
                return RestoreReason.ChangedSince;
            }

            if (path.LastIndexOf('/') is > 0 and var end)
            {
                owner.Mover.CreateFolder(to, path[..end]);
            }

            // Its contents decide, while they are copied: an original that is damaged too, or was changed without a new
            // time, goes nowhere.
            var copied = owner.Mover.CopyChecked(
                from, to, path, path, rule, expected, () =>
                {
                    if (present is null ? owner.Scanner.Find(to, path) is not null : owner.Scanner.Find(to, path)?.IsSameFile(present) != true)
                    {
                        throw new IOException("The copy was changed meanwhile.");
                    }
                }, token);
            var entry = known with { SizeB = copied.Size, TimeBUtc = copied.CopyModifiedUtc };
            _notes!.Write(note => owner.Store.SaveBaseline(link, [entry], note), new HistoryItem(path, present is null ? FileAct.Copied : FileAct.Replaced, Side.B));
            _copied++;
            return null;
        }

        private static bool IsRight(string root, string path, string expected, CancellationToken token)
        {
            try
            {
                return IsSame(FileMover.Hash(root, path, null, token), expected);
            }
            catch (IOException e) when (e is not FileInUseException)
            {
                return false; // it cannot be read, which is why it is to be copied again
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
