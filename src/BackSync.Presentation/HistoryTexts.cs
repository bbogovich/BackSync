using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>What happened, as sentences (R-HLT-002.C5).</summary>
internal static class HistoryTexts
{
    /// <summary>What an entry says: what it is about, how it ended and how many files it changed.</summary>
    public static string Of(HistoryEntry entry) => entry.Kind switch
    {
        HistoryKind.Run => OfRun(entry),
        HistoryKind.PutBack => Back(entry, Texts.HistoryPutBackNone, Texts.HistoryPutBackOne, Texts.HistoryPutBackMany),
        HistoryKind.Restore => Back(entry, Texts.HistoryRestoredNone, Texts.HistoryRestoredOne, Texts.HistoryRestoredMany),
        HistoryKind.Undo => Back(entry, Texts.HistoryUndoneNone, Texts.HistoryUndoneOne, Texts.HistoryUndoneMany),
        HistoryKind.Check => OfCheck(entry),
        HistoryKind.Repair => Back(entry, Texts.HistoryRepairNone, Texts.HistoryRepairOne, Texts.HistoryRepairMany),
        HistoryKind.FileAnswer => OfAnswer(entry),
        HistoryKind.Agreed => Texts.Format(entry.Asked == 1 ? Texts.HistoryAgreedOne : Texts.HistoryAgreedMany, entry.To, entry.Asked),
        HistoryKind.MatchAnswer => Texts.Format(Texts.HistoryMatched, entry.From, entry.To, ChoiceOf(entry)),
        HistoryKind.DriveAnswer => Texts.Format(
            entry.Answer switch
            {
                nameof(DriveAnswer.Known) => Texts.HistoryDriveKnown,
                nameof(DriveAnswer.Replacement) => Texts.HistoryDriveReplaced,
                _ => Texts.HistoryDriveOther,
            },
            entry.To),
        HistoryKind.DriveLeft => Texts.Format(Texts.HistoryDriveLeft, entry.To),
        HistoryKind.DriveBack => Texts.Format(Texts.HistoryDriveBack, entry.To, Away(entry)),
        HistoryKind.PlaceLeft => Texts.Format(Texts.HistoryPlaceLeft, entry.To),
        HistoryKind.PlaceBack => Texts.Format(Texts.HistoryPlaceBack, entry.To, Away(entry)),
        _ => throw new ArgumentOutOfRangeException(nameof(entry)),
    };

    /// <summary>What happened to one file of an entry.</summary>
    public static string Of(HistoryEntry entry, HistoryItem item)
    {
        if (entry.Kind == HistoryKind.FileAnswer)
        {
            return OfAnswer(entry);
        }

        var path = Shown(item.Path);
        var place = item.Side == Side.A ? entry.From : entry.To;
        return item.Act switch
        {
            FileAct.Skipped when entry.Kind == HistoryKind.Check => Texts.Format(Texts.HistoryFileDamaged, path, WhyOf(entry, item)),
            FileAct.Skipped => Texts.Format(Texts.HistoryFileSkipped, path, WhyOf(entry, item)),
            FileAct.Asked => Texts.Format(Texts.HistoryFileAsked, path),
            FileAct.Removed when entry.Kind == HistoryKind.Undo => Texts.Format(Texts.HistoryFileUndoneRemoved, path, place),
            _ when entry.Kind == HistoryKind.Undo => Texts.Format(Texts.HistoryFileUndoneReplaced, path, place),
            _ when entry.Kind is HistoryKind.PutBack or HistoryKind.Restore => Texts.Format(Texts.HistoryFileBack, path, place),
            FileAct.Copied => Texts.Format(Texts.HistoryFileCopied, path, place),
            FileAct.Replaced => Texts.Format(Texts.HistoryFileReplaced, path, place),
            FileAct.Removed => Texts.Format(Texts.HistoryFileRemoved, path, place),
            _ => throw new ArgumentOutOfRangeException(nameof(item)),
        };
    }

    /// <summary>Whether something was not done, or not without the user.</summary>
    public static bool IsProblem(HistoryEntry entry) => entry.Outcome is { } outcome && (outcome != RunOutcome.Complete || entry.Asked > 0);

    private static string OfRun(HistoryEntry entry)
    {
        var purpose = entry.Purpose ?? TaskPurpose.Backup;
        var isDone = entry.Outcome is RunOutcome.Complete or RunOutcome.CompleteWithSkips;
        List<string> parts = [];
        if (purpose == TaskPurpose.Checkpoint)
        {
            Part(entry.Copied > 0 && isDone, Files(entry.Copied)); // one that was not finished is removed
        }
        else if (purpose == TaskPurpose.Same)
        {
            var toSecond = entry.Copied + entry.Replaced - entry.ToFirst;
            Part(toSecond > 0, Texts.Format(Texts.HistoryFilesTo, Files(toSecond), entry.To));
            Part(entry.ToFirst > 0, toSecond > 0
                ? Texts.Format(Texts.HistoryAlsoTo, entry.ToFirst, entry.From) : Texts.Format(Texts.HistoryFilesTo, Files(entry.ToFirst), entry.From));
            Part(entry.Removed > 0, Texts.Format(Texts.HistoryRemoved, entry.Removed));
        }
        else
        {
            Part(entry.Copied > 0, Texts.Format(Texts.HistoryCopied, entry.Copied));
            Part(entry.Replaced > 0, Texts.Format(Texts.HistoryReplaced, entry.Replaced));
            Part(entry.Removed > 0, Texts.Format(Texts.HistoryRemoved, entry.Removed));
        }

        return With(LeadOf(entry, purpose), [.. parts, .. LeftOf(entry)]);

        void Part(bool isThere, string text)
        {
            if (isThere)
            {
                parts.Add(text);
            }
        }
    }

    private static string LeadOf(HistoryEntry entry, TaskPurpose purpose)
    {
        var (from, to) = (entry.From, entry.To);
        return (entry.Outcome, purpose) switch
        {
            (RunOutcome.Complete or RunOutcome.CompleteWithSkips, TaskPurpose.Same) => Texts.HistoryCaughtUp,
            (RunOutcome.Complete or RunOutcome.CompleteWithSkips, TaskPurpose.Checkpoint) => Texts.Format(Texts.HistoryCheckpoint, to),
            (RunOutcome.Complete or RunOutcome.CompleteWithSkips, _) => Texts.Format(Texts.HistoryUpdated, to),
            (RunOutcome.Held, TaskPurpose.Same) => Texts.Format(Texts.HistorySyncHeld, from, to),
            (RunOutcome.Held, _) => Texts.Format(Texts.HistoryHeld, to),
            (RunOutcome.Failed, TaskPurpose.Same) => entry.MissingBytes > 0
                ? Texts.Format(Texts.HistorySyncNoRoom, from, to, SizeText.Of(entry.MissingBytes)) : Texts.Format(Texts.HistorySyncFailed, from, to),
            (RunOutcome.Failed, TaskPurpose.Checkpoint) => entry.MissingBytes > 0
                ? Texts.Format(Texts.HistoryCheckpointNoRoom, to, SizeText.Of(entry.MissingBytes)) : Texts.Format(Texts.HistoryCheckpointFailed, to),
            (RunOutcome.Failed, _) => entry.MissingBytes > 0
                ? Texts.Format(Texts.HistoryNoRoom, to, SizeText.Of(entry.MissingBytes)) : Texts.Format(Texts.HistoryFailed, to),
            (_, TaskPurpose.Checkpoint) => Texts.Format(Texts.HistoryCheckpointStopped, to),
            (_, TaskPurpose.Same) => Texts.Format(entry.Changed > 0 ? Texts.HistorySyncStopped : Texts.HistorySyncStoppedNothing, from, to),
            _ => Texts.Format(entry.Changed > 0 ? Texts.HistoryStopped : Texts.HistoryStoppedNothing, to),
        };
    }

    private static string Back(HistoryEntry entry, string none, string one, string many)
    {
        var text = Texts.Format(entry.Changed switch { 0 => none, 1 => one, _ => many }, entry.To, entry.Changed);
        var isWhole = entry.Outcome is RunOutcome.Complete or RunOutcome.CompleteWithSkips || entry.Changed == 0;
        return With(isWhole ? text : Texts.Format(Texts.HistoryNotAll, text), [.. LeftOf(entry)]);
    }

    private static IEnumerable<string> LeftOf(HistoryEntry entry)
    {
        if (entry.Skipped > 0)
        {
            yield return Texts.Format(Texts.HistorySkipped, entry.Skipped);
        }

        if (entry.Asked > 0)
        {
            yield return Texts.Format(Texts.HistoryAsked, entry.Asked);
        }
    }

    private static string With(string lead, string[] parts) =>
        parts.Length == 0 ? lead : Texts.Format(Texts.HistoryAnd, lead, string.Join(", ", parts));

    private static string OfAnswer(HistoryEntry entry)
    {
        var path = Shown(entry.Path ?? "");
        return entry.Answer switch
        {
            nameof(FileAnswer.First) => Texts.Format(Texts.HistoryKeptOne, path, entry.From),
            nameof(FileAnswer.Second) => Texts.Format(Texts.HistoryKeptOne, path, entry.To),
            nameof(FileAnswer.Both) => Texts.Format(Texts.HistoryKeptBoth, path),
            _ => Texts.Format(Texts.HistoryKeptNone, path),
        };
    }

    private static string ChoiceOf(HistoryEntry entry) => entry.Answer switch
    {
        nameof(MatchChoice.Newer) => Texts.MatchNewer,
        nameof(MatchChoice.First) => Texts.Format(Texts.MatchKeepOn, entry.From),
        nameof(MatchChoice.Second) => Texts.Format(Texts.MatchKeepOn, entry.To),
        nameof(MatchChoice.Both) => Texts.MatchBoth,
        _ => Texts.MatchOneByOne,
    };

    private static string WhyOf(HistoryEntry entry, HistoryItem item) => entry.Kind switch
    {
        HistoryKind.Check => Enum.TryParse<DamageReason>(item.Reason, out var damage) ? DamagedRow.WhyOf(damage) : "",
        HistoryKind.Repair => Enum.TryParse<RestoreReason>(item.Reason, out var left) ? DriveCheckViewModel.WhyLeft(left) : "",
        HistoryKind.Restore or HistoryKind.Undo => Enum.TryParse<RestoreReason>(item.Reason, out var left) ? LeftRow.WhyOf(left) : "",
        _ => Enum.TryParse<SkipReason>(item.Reason, out var skipped) ? SkippedFile.WhyOf(new(item.Path, skipped)) : "",
    };

    /// <summary>What was copied are here the files that were compared, what was skipped the damaged ones.</summary>
    private static string OfCheck(HistoryEntry entry)
    {
        var isWhole = entry.Outcome is RunOutcome.Complete or RunOutcome.CompleteWithSkips;
        var files = Texts.Format(Texts.HistoryCheckFiles, Files(entry.Copied));
        List<string> parts = [entry.Outcome == RunOutcome.Complete ? Texts.Format(Texts.HistoryCheckFine, files) : files];
        if (entry.Skipped > 0)
        {
            parts.Add(Texts.Format(Texts.HistoryCheckDamaged, entry.Skipped));
        }

        if (entry.Asked > 0)
        {
            parts.Add(Texts.Format(Texts.HistoryCheckUnjudged, entry.Asked));
        }

        return With(Texts.Format(isWhole ? Texts.HistoryChecked : Texts.HistoryCheckStopped, entry.To), [.. parts]);
    }

    private static string Away(HistoryEntry entry)
    {
        var away = entry.StartedUtc - (entry.SinceUtc ?? entry.StartedUtc);
        return away switch
        {
            { TotalHours: < 1 } => Texts.HistoryLessThanHour,
            { TotalHours: < 2 } => Texts.HistoryHour,
            { TotalDays: < 1 } => Texts.Format(Texts.HistoryHours, (int)away.TotalHours),
            { TotalDays: < 2 } => Texts.RemovedDay,
            _ => Texts.Format(Texts.RemovedDays, (int)away.TotalDays),
        };
    }

    private static string Files(int count) => count == 1 ? Texts.HistoryOneFile : Texts.Format(Texts.HistoryManyFiles, count);

    private static string Shown(string path) => path.Replace('/', '\\');
}
