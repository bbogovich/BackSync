namespace BackSync.Core;

/// <summary>The two sides of a link, as in the baseline: A is the source, B the destination.</summary>
public enum Side
{
    A,
    B,
}

/// <summary>What a step of a two-way sync does.</summary>
public enum StepKind
{
    CreateFolder,

    /// <summary>Copies the file to the target, in place of the one that is there, if any.</summary>
    Copy,

    /// <summary>
    /// Copies side B's version under a new name to both sides, and then side A's in place of it, so that both have both
    /// (R-SYN-002.C7).
    /// </summary>
    KeepBoth,

    /// <summary>Reads both files: equal contents are agreed, others become a question.</summary>
    Compare,
    RemoveFile,
    RemoveFolder,
}

/// <summary>One step, and what each side held when it was planned.</summary>
/// <param name="Target">The side that is changed; <see cref="StepKind.Compare"/> changes none.</param>
/// <param name="A">What the scan found on side A; null when there was nothing.</param>
/// <param name="B">What the scan found on side B; null when there was nothing.</param>
public sealed record SyncStep(StepKind Kind, string Path, Side Target, FileEntry? A, FileEntry? B)
{
    /// <summary>The path as the target spells it (R-CPY-003.C4).</summary>
    public string TargetPath { get; init; } = (Target == Side.A ? A : B)?.Path ?? Path;

    /// <summary>The new name of side B's version; only for <see cref="StepKind.KeepBoth"/>.</summary>
    public string? NewName { get; init; }

    /// <summary>What the target held.</summary>
    public FileEntry? Old => Target == Side.A ? A : B;

    /// <summary>What the other side held.</summary>
    public FileEntry? New => Target == Side.A ? B : A;
}

/// <summary>What the user is asked (M-QUE-1).</summary>
public enum QuestionKind
{
    /// <summary>Both sides have something else than before. It may be a file on one and a folder on the other.</summary>
    TwoVersions,

    /// <summary>One side has something else than before, and the other has nothing any more.</summary>
    EditedAndDeleted,
}

/// <summary>Something only the user can decide, and what each side held.</summary>
public sealed record SyncQuestion(QuestionKind Kind, string Path, FileEntry? A, FileEntry? B);

/// <summary>What a two-way sync is going to do.</summary>
/// <param name="Steps">In the order in which they are carried out.</param>
/// <param name="Agreed">Folders, and in the first match files, that both sides already have, to be added to the baseline.</param>
/// <param name="Forgotten">Paths to be taken out of the baseline, before leftovers are deleted.</param>
/// <param name="Skipped">Paths that are left as they are on both sides.</param>
public sealed record SyncPlan(
    IReadOnlyList<SyncStep> Steps, IReadOnlyList<BaselineEntry> Agreed, IReadOnlyList<string> Forgotten,
    IReadOnlyList<SyncQuestion> Questions, IReadOnlyList<SkippedPath> Skipped);

/// <summary>Plans a two-way sync from two scans and the baseline, with no access to files or the clock (A-CORE-1.K1).</summary>
public static class SyncPlanner
{
    /// <summary>
    /// Compares each side with what it held when both last agreed (R-SYN-001). Times are only compared with earlier
    /// times of the same side. Which paths are one path is up to <see cref="PathNames"/>.
    /// </summary>
    /// <param name="baseline">Its entry for the folder itself says nothing about what is in it.</param>
    /// <param name="largestOnA">The size of the largest file that the drive of side A can hold.</param>
    /// <param name="largestOnB">The same of side B.</param>
    public static SyncPlan Plan(ScanResult a, ScanResult b, IReadOnlyList<BaselineEntry> baseline, long largestOnA = long.MaxValue,
        long largestOnB = long.MaxValue) => Plan(a, b, baseline, largestOnA, largestOnB, null);

    /// <param name="match">For the first match, which has no baseline; null once it is completed.</param>
    internal static SyncPlan Plan(
        ScanResult a, ScanResult b, IReadOnlyList<BaselineEntry> baseline, long largestOnA, long largestOnB, MatchRules? match)
    {
        var names = PathNames.Comparer;
        List<SkippedPath> skipped = [];
        List<SyncQuestion> questions = [];
        List<string> forgotten = [];
        List<SyncStep> creates = [], compares = [], copies = [], removals = [], folderRemovals = [];
        List<BaselineEntry> agreed = [], equal = [];

        // Nothing at or below a blocked path is touched. A held folder has something in it that stays, a needed one
        // something that the other side is to get.
        HashSet<string> blocked = new(names), held = new(names), needed = new(names), given = new(names);

        foreach (var skip in a.Skipped.Concat(b.Skipped))
        {
            if (blocked.Add(skip.Path))
            {
                skipped.Add(skip);
                held.UnionWith(Paths.Above(skip.Path));
            }
        }

        foreach (var path in a.LeftOut.Concat(b.LeftOut))
        {
            held.UnionWith(Paths.Above(path));
        }

        var onA = Index(a);
        var onB = Index(b);
        var known = baseline.Where(e => e.Path.Length > 0).ToDictionary(e => e.Path, names);
        var leftOut = a.LeftOut.Concat(b.LeftOut).ToHashSet(names);
        var cutOnA = a.Leftovers.ToHashSet(names);
        var cutOnB = b.Leftovers.ToHashSet(names);
        List<(string Path, FileEntry? A, FileEntry? B, bool IsKnown)> folders = [];

        // A folder's path is a prefix of the paths in it, so it sorts before them.
        foreach (var path in new SortedSet<string>(onA.Keys.Concat(onB.Keys).Concat(known.Keys), names))
        {
            if (IsBlocked(path))
            {
                continue;
            }

            var inA = onA.GetValueOrDefault(path);
            var inB = onB.GetValueOrDefault(path);
            var last = known.GetValueOrDefault(path);
            if ((inA ?? inB) is not { } any)
            {
                forgotten.Add(last!.Path);
                continue;
            }

            var part = path + FileMover.PartSuffix;
            if (last is { IsFolder: false } && ((inA is null && cutOnA.Contains(part)) || (inB is null && cutOnB.Contains(part))))
            {
                // BackSync set the file aside and was cut off before the new one had its name. Nobody deleted it.
                forgotten.Add(last.Path);
                last = null;
            }

            if (inA is not null && inB is not null && inA.IsFolder != inB.IsFolder)
            {
                Ask(QuestionKind.TwoVersions);
            }
            else if ((inA is null || inB is null) && last is not null && last.IsFolder != any.IsFolder)
            {
                Ask(QuestionKind.EditedAndDeleted);
            }
            else if (any.IsFolder && last is null && (inA is null || inB is null) && HasBadName(any))
            {
                Skip(SkipReason.NameNotAllowed);
            }
            else if (any.IsFolder)
            {
                folders.Add((any.Path, inA, inB, last is { IsFolder: true }));
            }
            else
            {
                PlanFile(last is { IsFolder: true } ? null : last);
            }

            void PlanFile(BaselineEntry? before)
            {
                var sameA = inA is not null && before is not null && IsSame(inA, before.SizeA, before.TimeAUtc);
                var sameB = inB is not null && before is not null && IsSame(inB, before.SizeB, before.TimeBUtc);
                if (inA is not null && inB is not null)
                {
                    if (match is not null)
                    {
                        Match(inA, inB);
                    }
                    else if (sameA != sameB)
                    {
                        Copy(sameA ? Side.A : Side.B);
                    }
                    else if (!sameA && inA.Size == inB.Size)
                    {
                        compares.Add(new SyncStep(StepKind.Compare, inA.Path, Side.B, inA, inB));
                    }
                    else if (!sameA)
                    {
                        Ask(QuestionKind.TwoVersions);
                    }
                }
                else if (before is null)
                {
                    Copy(inA is null ? Side.A : Side.B);
                }
                else if (sameA || sameB)
                {
                    removals.Add(new SyncStep(StepKind.RemoveFile, any.Path, sameA ? Side.A : Side.B, inA, inB));
                }
                else
                {
                    Ask(QuestionKind.EditedAndDeleted);
                }
            }

            void Match(FileEntry fileA, FileEntry fileB)
            {
                if (match.AgreedOn(fileA, fileB) is { } same)
                {
                    equal.Add(same);
                    return;
                }

                switch (match.ChoiceFor(fileA, fileB))
                {
                    case MatchChoice.First:
                        Copy(Side.B);
                        break;

                    case MatchChoice.Second:
                        Copy(Side.A);
                        break;

                    case MatchChoice.Both:
                        KeepBoth(fileA, fileB);
                        break;

                    default:
                        Ask(QuestionKind.TwoVersions);
                        break;
                }
            }

            void KeepBoth(FileEntry fileA, FileEntry fileB)
            {
                var name = match.NewNameFor(Paths.NameOf(fileB.Path), n => IsFree(Paths.Beside(path, n)));
                var there = Paths.Beside(path, name);
                if (onA.ContainsKey(there) || onB.ContainsKey(there))
                {
                    Copy(Side.B); // an earlier try gave it this name already
                }
                else if (fileB.Size > largestOnA || fileA.Size > largestOnB)
                {
                    Skip(SkipReason.TooLarge);
                }
                else if (WindowsNames.Find(name) is not null)
                {
                    Skip(SkipReason.NameNotAllowed);
                }
                else
                {
                    given.Add(there);
                    copies.Add(NewStep(StepKind.KeepBoth, fileA.Path, Side.B, inA, inB) with { NewName = name });
                }

                // A file with this very version is one that a match which was cut off has copied.
                bool IsFree(string other) =>
                    !given.Contains(other) && !blocked.Contains(other) && !leftOut.Contains(other)
                    && IsVersion(onA.GetValueOrDefault(other)) && IsVersion(onB.GetValueOrDefault(other));

                bool IsVersion(FileEntry? other) =>
                    other is null || (!other.IsFolder && IsSame(other, fileB.Size, fileB.ModifiedUtc));
            }

            void Copy(Side target)
            {
                var (old, added) = target == Side.A ? (inA, inB!) : (inB, inA!);
                if (added.Size > (target == Side.A ? largestOnA : largestOnB))
                {
                    Skip(SkipReason.TooLarge);
                }
                else if (old is null && HasBadName(added))
                {
                    Skip(SkipReason.NameNotAllowed);
                }
                else
                {
                    copies.Add(NewStep(StepKind.Copy, added.Path, target, inA, inB));
                    needed.UnionWith(Paths.Above(path));
                }
            }

            // The baseline stays as it is, so the path is planned in the same way each time and never taken for deleted.
            void Skip(SkipReason reason)
            {
                skipped.Add(new SkippedPath(any.Path, reason));
                Leave();
            }

            void Ask(QuestionKind kind)
            {
                questions.Add(new SyncQuestion(kind, any.Path, inA, inB));
                Leave();
            }

            void Leave()
            {
                blocked.Add(path);
                held.UnionWith(Paths.Above(path));
            }
        }

        // The deepest first, so that it is known of each folder what happens to the folders in it.
        folders.Reverse();
        foreach (var (path, inA, inB, isKnown) in folders)
        {
            if (inA is not null && inB is not null)
            {
                if (!isKnown)
                {
                    agreed.Add(FolderEntry(path));
                }
            }
            else if (!isKnown || needed.Contains(path))
            {
                creates.Add(NewStep(StepKind.CreateFolder, path, inA is null ? Side.A : Side.B, inA, inB));
                needed.UnionWith(Paths.Above(path));
            }
            else if (!held.Contains(path))
            {
                folderRemovals.Add(new SyncStep(StepKind.RemoveFolder, path, inA is null ? Side.B : Side.A, inA, inB));
            }
        }

        creates.Reverse();
        agreed.Reverse();
        return new SyncPlan(
            [.. creates, .. compares, .. copies, .. removals, .. folderRemovals], [.. agreed, .. equal], forgotten, questions, skipped);

        static bool HasBadName(FileEntry entry) => WindowsNames.Find(Paths.NameOf(entry.Path)) is not null;

        SyncStep NewStep(StepKind kind, string path, Side target, FileEntry? inA, FileEntry? inB) => new(kind, path, target, inA, inB)
        {
            TargetPath = (target == Side.A ? inA : inB)?.Path ?? Paths.SpelledIn(target == Side.A ? onA : onB, path),
        };

        Dictionary<string, FileEntry> Index(ScanResult side)
        {
            var index = new Dictionary<string, FileEntry>(names);
            foreach (var same in side.Entries.GroupBy(e => e.Path, names).OrderBy(g => g.Key, names))
            {
                index[same.Key] = same.First();
                if (same.Count() > 1 && !IsBlocked(same.Key))
                {
                    blocked.Add(same.Key);
                    held.UnionWith(Paths.Above(same.Key));
                    skipped.AddRange(same.Select(e => new SkippedPath(e.Path, SkipReason.SameName)));
                }
            }

            return index;
        }

        bool IsBlocked(string path) => blocked.Count > 0 && (blocked.Contains(path) || Paths.Above(path).Any(blocked.Contains));
    }

    /// <summary>What the baseline holds of a folder: only that it is one.</summary>
    internal static BaselineEntry FolderEntry(string path) => new(path, true, 0, DateTime.UnixEpoch, 0, DateTime.UnixEpoch);

    internal static bool IsSame(FileEntry now, long size, DateTime timeUtc) =>
        now.Size == size && (now.ModifiedUtc - timeUtc).Duration() <= BackupPlanner.TimeTolerance;
}
