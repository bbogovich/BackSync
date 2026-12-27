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

    /// <summary>The path of the question whose answer the step carries out, or null (R-SAF-001.C4).</summary>
    public string? Answers { get; init; }

    /// <summary>Whether that question is settled when the step is done.</summary>
    public bool Settles { get; init; }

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
public sealed record SyncQuestion(QuestionKind Kind, string Path, FileEntry? A, FileEntry? B)
{
    /// <summary>Whether one of the two is a folder. There is no second name for it, so both cannot be kept.</summary>
    public bool HasFolder => A is { IsFolder: true } || B is { IsFolder: true };

    /// <summary>Whether the answer is one of those that the question allows.</summary>
    public bool CanBeAnswered(FileAnswer answer) => answer switch
    {
        FileAnswer.First => A is not null,
        FileAnswer.Second => B is not null,
        FileAnswer.Both => A is not null && B is not null && !HasFolder,
        _ => A is null || B is null,
    };

    /// <summary>Whether both sides are as they were in the other question (R-SAF-001.C5).</summary>
    internal bool IsSame(SyncQuestion other) => IsSame(A, other.A) && IsSame(B, other.B);

    private static bool IsSame(FileEntry? one, FileEntry? other) =>
        one is null || other is null ? one is null && other is null : one.IsSameFile(other);
}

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
        long largestOnB = long.MaxValue) => Plan(a, b, baseline, largestOnA, largestOnB, null, null);

    /// <param name="match">For the first match, which has no baseline; null once it is completed.</param>
    /// <param name="asked">The questions that are open. A path in question is only changed by an answer (R-SAF-001.C1).</param>
    internal static SyncPlan Plan(
        ScanResult a, ScanResult b, IReadOnlyList<BaselineEntry> baseline, long largestOnA, long largestOnB, MatchRules? match,
        FileQuestions? asked)
    {
        var names = PathNames.Comparer;
        List<SkippedPath> skipped = [];
        List<SyncQuestion> questions = [];
        List<string> forgotten = [];
        List<SyncStep> clears = [], creates = [], compares = [], copies = [], removals = [], folderRemovals = [];
        List<BaselineEntry> agreed = [], equal = [];

        // Nothing at or below a blocked path is touched. A held folder has something in it that stays, a needed one
        // something that the other side is to get.
        HashSet<string> blocked = new(names), held = new(names), needed = new(names), given = new(names);

        // Folders that an answer copies whole, whatever was known about what is in them.
        HashSet<string> chosen = new(names);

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
        List<(string Path, FileEntry? A, FileEntry? B, bool IsKnown, string? Answers)> folders = [];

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

            // Left out by one scan and perhaps not by the other, when the names to leave out were changed in between.
            // It is not known here any more, so that it looks deleted on neither side when it comes back.
            if (IsLeftOut(path))
            {
                if (last is not null)
                {
                    forgotten.Add(last.Path);
                }

                continue;
            }

            if ((inA ?? inB) is not { } any)
            {
                forgotten.Add(last!.Path);
                continue;
            }

            var open = asked?.On(path);
            var answers = Paths.Above(path).FirstOrDefault(chosen.Contains);
            var part = path + FileMover.PartSuffix;
            var isCut = (inA is null && cutOnA.Contains(part)) || (inB is null && cutOnB.Contains(part));

            // A file that BackSync set aside before it was cut off, so that the new one has no name yet, was deleted by
            // nobody. While it was in question only an answer can have done that.
            if (answers is not null || (isCut && (open is null ? last is { IsFolder: false } : open.Answer is not null)))
            {
                if (last is not null)
                {
                    forgotten.Add(last.Path);
                }

                (last, open) = (null, null);
            }

            // The user brought it back, so it is new on the side that lacks it (R-RST-002.C7).
            if (last?.BroughtBack is { } side && (side == Side.A ? inA : inB) is not null && (side == Side.A ? inB : inA) is null)
            {
                forgotten.Add(last.Path);
                (last, open) = (null, null);
            }

            var isShown = open?.Asked.IsSame(Question()) == true;
            if (match is null && isShown && open!.Answer is { } answer && open.Asked.CanBeAnswered(answer))
            {
                answers = path;
                CarryOut(answer);
            }
            else if (inA is not null && inB is not null && inA.IsFolder != inB.IsFolder)
            {
                Ask();
            }
            else if ((inA is null || inB is null) && (open is not null || (last is not null && last.IsFolder != any.IsFolder)))
            {
                Ask();
            }
            else if (any.IsFolder && last is null && (inA is null || inB is null) && HasBadName(any))
            {
                Skip(SkipReason.NameNotAllowed);
            }
            else if (any.IsFolder)
            {
                folders.Add((any.Path, inA, inB, last is { IsFolder: true } && (last.BroughtBack is null || inA is null || inB is null), answers));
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
                    else if (sameA != sameB && open is null)
                    {
                        Copy(sameA ? Side.A : Side.B);
                    }
                    else if (sameA && sameB)
                    {
                        // Nothing to do. A question about it is withdrawn.
                        if (before!.BroughtBack is not null)
                        {
                            equal.Add(before with { BroughtBack = null });
                        }
                    }
                    else if (inA.Size == inB.Size && !isShown)
                    {
                        compares.Add(new SyncStep(StepKind.Compare, inA.Path, Side.B, inA, inB));
                    }
                    else
                    {
                        Ask();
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
                    Ask();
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
                        Ask();
                        break;
                }
            }

            void CarryOut(FileAnswer decided)
            {
                switch (decided)
                {
                    case FileAnswer.Both:
                        KeepBoth(inA!, inB!);
                        break;

                    case FileAnswer.Delete when any.IsFolder:
                        Clear(any, inA is null ? Side.B : Side.A, true);
                        break;

                    case FileAnswer.Delete:
                        clears.Add(AnswerStep(StepKind.RemoveFile, any, inA is null ? Side.B : Side.A, inA, inB) with { Settles = true });
                        break;

                    default:
                        Keep(decided == FileAnswer.First ? Side.B : Side.A);
                        break;
                }

                if (!chosen.Contains(path))
                {
                    // No folder is left here. What was known of one must not make a later one look deleted.
                    forgotten.AddRange(known.Keys.Where(k => Paths.Above(k).Contains(path, names)));
                }
            }

            // A folder and a file cannot take each other's place, so the one that was not chosen goes first.
            void Keep(Side target)
            {
                var (kept, old) = target == Side.A ? (inB!, inA) : (inA!, inB);
                if (old is not null && old.IsFolder != kept.IsFolder)
                {
                    if (old.IsFolder && !Clear(old, target, false))
                    {
                        return;
                    }

                    if (!old.IsFolder)
                    {
                        clears.Add(AnswerStep(StepKind.RemoveFile, old, target, inA, inB));
                    }

                    inA = target == Side.A ? null : inA;
                    inB = target == Side.B ? null : inB;
                }

                if (kept.IsFolder)
                {
                    chosen.Add(path);
                    folders.Add((kept.Path, inA, inB, false, path));
                }
                else
                {
                    Copy(target);
                    if (blocked.Contains(path))
                    {
                        clears.RemoveAll(s => s.Answers == path);
                    }

                    blocked.Add(path); // what was in the folder is dealt with
                }
            }

            // Removes the folder with all that is in it, or nothing when something in it is not known or not looked at.
            bool Clear(FileEntry folder, Side side, bool settles)
            {
                var inFolder = (side == Side.A ? onA : onB).Values.Where(e => Paths.Above(e.Path).Contains(path, names)).ToList();
                if (blocked.Concat(leftOut).Any(p => Paths.Above(p).Contains(path, names)))
                {
                    Skip(SkipReason.FileAndFolder);
                    return false;
                }

                foreach (var entry in inFolder.OrderBy(e => e.IsFolder).ThenByDescending(e => e.Path, names))
                {
                    var kind = entry.IsFolder ? StepKind.RemoveFolder : StepKind.RemoveFile;
                    clears.Add(AnswerStep(kind, entry, side, side == Side.A ? entry : null, side == Side.B ? entry : null));
                }

                clears.Add(AnswerStep(StepKind.RemoveFolder, folder, side, inA, inB) with { Settles = settles });
                if (settles)
                {
                    blocked.Add(path);
                }

                return true;
            }

            SyncStep AnswerStep(StepKind kind, FileEntry entry, Side target, FileEntry? stepA, FileEntry? stepB) =>
                new(kind, entry.Path, target, stepA, stepB) { Answers = path };

            void KeepBoth(FileEntry fileA, FileEntry fileB)
            {
                var name = MatchRules.NewNameFor(Paths.NameOf(fileB.Path), match?.NameOfB ?? asked!.NameOfB, n => IsFree(Paths.Beside(path, n)));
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
                    copies.Add(NewStep(StepKind.KeepBoth, fileA.Path, Side.B, inA, inB) with { NewName = name, Answers = answers, Settles = true });
                }

                // A file with this very version is one that a run which was cut off has copied, unless it is just being
                // removed because a side has it no more.
                bool IsFree(string other) =>
                    !given.Contains(other) && !blocked.Contains(other) && !leftOut.Contains(other)
                    && IsVersion(onA.GetValueOrDefault(other)) && IsVersion(onB.GetValueOrDefault(other))
                    && (!known.ContainsKey(other) || (onA.ContainsKey(other) && onB.ContainsKey(other)));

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
                    copies.Add(NewStep(StepKind.Copy, added.Path, target, inA, inB) with { Answers = answers, Settles = answers == path });
                    needed.UnionWith(Paths.Above(path));
                }
            }

            // The baseline stays as it is, so the path is planned in the same way each time and never taken for deleted.
            void Skip(SkipReason reason)
            {
                skipped.Add(new SkippedPath(any.Path, reason));
                Leave();
            }

            void Ask()
            {
                questions.Add(Question());
                Leave();
            }

            SyncQuestion Question() => new(
                inA is null || inB is null ? QuestionKind.EditedAndDeleted : QuestionKind.TwoVersions, any.Path, StateOf(a, inA),
                StateOf(b, inB));

            void Leave()
            {
                blocked.Add(path);
                held.UnionWith(Paths.Above(path));
            }
        }

        // The deepest first, so that it is known of each folder what happens to the folders in it.
        folders.Reverse();
        foreach (var (path, inA, inB, isKnown, answers) in folders)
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
                creates.Add(NewStep(StepKind.CreateFolder, path, inA is null ? Side.A : Side.B, inA, inB) with { Answers = answers, Settles = answers == path });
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
            [.. clears, .. creates, .. compares, .. copies, .. removals, .. folderRemovals], [.. agreed, .. equal], forgotten, questions, skipped);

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

        bool IsLeftOut(string path) => leftOut.Count > 0 && Paths.Above(path).Prepend(path).Any(leftOut.Contains);

        bool IsBlocked(string path) => blocked.Count > 0 && (blocked.Contains(path) || Paths.Above(path).Any(blocked.Contains));
    }

    /// <summary>A folder with the size of all files in it and the latest time, so that a change in it is noticed (R-SAF-001.C5).</summary>
    private static FileEntry? StateOf(ScanResult side, FileEntry? entry)
    {
        if (entry is not { IsFolder: true })
        {
            return entry;
        }

        var inFolder = side.Entries.Where(e => Paths.Above(e.Path).Contains(entry.Path, PathNames.Comparer)).Append(entry).ToList();
        return entry with { Size = inFolder.Where(e => !e.IsFolder).Sum(e => e.Size), ModifiedUtc = inFolder.Max(e => e.ModifiedUtc) };
    }

    /// <summary>What the baseline holds of a folder: only that it is one.</summary>
    internal static BaselineEntry FolderEntry(string path) => new(path, true, 0, DateTime.UnixEpoch, 0, DateTime.UnixEpoch);

    internal static bool IsSame(FileEntry now, long size, DateTime timeUtc) =>
        now.Size == size && (now.ModifiedUtc - timeUtc).Duration() <= BackupPlanner.TimeTolerance;
}
