using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>What a run would do with a file or folder, as the list of the preview is filtered (DLG-TASK-01.E2).</summary>
public enum PreviewKind
{
    Copy,
    Replace,
    Remove,

    /// <summary>The user is asked, or was asked already, and the run leaves it as it is.</summary>
    Ask,

    /// <summary>Only the run finds out, because the files have to be read.</summary>
    Compare,
    Skip,

    /// <summary>Folders, and files that only get another date.</summary>
    Other,
}

/// <summary>One line of the preview.</summary>
/// <param name="Where">For what is left as it is, the reason.</param>
/// <param name="Announcement">The row as one sentence, for screen readers (A1).</param>
public sealed record PreviewRow(PreviewKind Kind, string What, string File, string Where, string Announcement)
{
    internal static PreviewRow Of(PreviewStep step, string folder)
    {
        var (kind, what, where) = step.Act switch
        {
            PreviewAct.Copy => (PreviewKind.Copy, Texts.PreviewCopy, Texts.PreviewTo),
            PreviewAct.Replace => (PreviewKind.Replace, Texts.PreviewReplace, Texts.PreviewIn),
            PreviewAct.RemoveFile => (PreviewKind.Remove, Texts.PreviewRemove, Texts.PreviewFrom),
            PreviewAct.Compare => (PreviewKind.Compare, Texts.PreviewCompare, Texts.PreviewInBoth),
            PreviewAct.CreateFolder => (PreviewKind.Other, Texts.PreviewMakeFolder, Texts.PreviewIn),
            PreviewAct.RemoveFolder => (PreviewKind.Other, Texts.PreviewRemoveFolder, Texts.PreviewFrom),
            PreviewAct.SetTime => (PreviewKind.Other, Texts.PreviewSetDate, Texts.PreviewIn),
            _ => throw new ArgumentOutOfRangeException(nameof(step)),
        };
        return Of(kind, what, step.Path, Texts.Format(where, folder));
    }

    internal static PreviewRow Asked(string path, string where) => Of(PreviewKind.Ask, Texts.PreviewAsk, path, where);

    internal static PreviewRow Of(SkippedPath skipped)
    {
        var (file, why) = (Shown(skipped.Path), SkippedFile.WhyOf(skipped));
        return new PreviewRow(PreviewKind.Skip, Texts.PreviewSkip, file, why, $"{Texts.PreviewSkip}: {file}. {why}");
    }

    /// <summary>What the list is filtered by.</summary>
    internal static string NameOf(PreviewKind kind) => kind switch
    {
        PreviewKind.Copy => Texts.PreviewCopy,
        PreviewKind.Replace => Texts.PreviewReplace,
        PreviewKind.Remove => Texts.PreviewRemove,
        PreviewKind.Ask => Texts.PreviewAsk,
        PreviewKind.Compare => Texts.PreviewCompare,
        PreviewKind.Skip => Texts.PreviewSkip,
        PreviewKind.Other => Texts.PreviewOther,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static PreviewRow Of(PreviewKind kind, string what, string path, string where)
    {
        var file = Shown(path);
        return new PreviewRow(kind, what, file, where, $"{what} {file} {where}");
    }

    private static string Shown(string path) => path.Replace('/', '\\');
}

/// <summary>What a run would do for one destination: the counts, and what keeps it from doing it.</summary>
public sealed class PreviewPart
{
    private PreviewPart()
    {
    }

    /// <summary>Which destination it is; null when there is one only.</summary>
    public string? Folder { get; private init; }

    /// <summary>How many files of each kind (E1); null when there is nothing or it is not known.</summary>
    public string? Counts { get; private init; }

    /// <summary>What the run would ask before it changes anything, otherwise null.</summary>
    public string? Asks { get; private init; }

    /// <summary>Why nothing would be copied, or why it is not known; otherwise null.</summary>
    public string? Problem { get; private init; }

    /// <summary>What only the run finds out, and the room that the copies take; otherwise null.</summary>
    public string? More { get; private init; }

    /// <summary>Whether a run would change or ask something.</summary>
    internal bool DoesSomething { get; private init; }

    internal bool IsKnown { get; private init; }

    internal static PreviewPart Failed(string name) => new() { Problem = Texts.PreviewFailed.With(name) };

    internal static (PreviewPart Part, IReadOnlyList<PreviewRow> Rows) Of(
        DestinationPreview one, CardSetup setup, string original, bool isOneOfSeveral)
    {
        var heading = isOneOfSeveral ? one.Folder : null;
        if (one.Result is not { } result)
        {
            return (new() { Folder = heading, Problem = Texts.PreviewFailed.With(one.Folder) }, []);
        }

        if (result.State == PreviewState.Away)
        {
            var away = one.Away.Count == 0 ? [one.Folder] : one.Away.Select(a => a.Folder);
            return (new() { Folder = heading, Problem = Texts.PreviewAway.With(string.Join("”, “", away)) }, []);
        }

        IReadOnlyList<PreviewRow> rows = result.State == PreviewState.Asks ? AskedFirst(result, NameOf) :
        [
            .. result.Steps.Select(s => PreviewRow.Of(s, NameOf(s.Side))),
            .. result.Questions.Select(q => PreviewRow.Asked(q.Path, Texts.PreviewInBoth)),
            .. result.Skipped.Select(PreviewRow.Of),
        ];
        var missing = result.Room.FirstOrDefault(r => r.Missing > 0);
        return (new()
        {
            Folder = heading,
            Counts = CountsOf(rows, result.Steps),
            Asks = AsksOf(result, setup, NameOf),
            Problem = missing is null ? null : Texts.PreviewNoRoom.With(NameOf(missing.Side), SizeText.Of(missing.Missing)),
            More = MoreOf(rows, result, NameOf),
            DoesSomething = result.State == PreviewState.Asks || result.Steps.Count > 0 || result.Questions.Count > 0,
            IsKnown = true,
        }, rows);

        string NameOf(Side side) => side == Side.A ? original : one.Folder;
    }

    /// <summary>The files that the first question is about.</summary>
    private static IReadOnlyList<PreviewRow> AskedFirst(RunPreview result, Func<Side, string> nameOf) =>
    [
        .. (result.First is { } first ? first.Replaced.Concat(first.Removed) : [])
            .Select(f => PreviewRow.Asked(f.Path, Texts.Format(Texts.PreviewIn, nameOf(Side.B)))),
        .. (result.Match?.Different ?? []).Select(q => PreviewRow.Asked(q.Path, Texts.PreviewInBoth)),
        .. result.Large.SelectMany(l => l.Files.Select(
            f => PreviewRow.Asked(f.Old.Path, Texts.Format(Texts.PreviewIn, nameOf(l.Arose == Side.A ? Side.B : Side.A))))),
    ];

    /// <summary>"12 files will be copied (3 MB) · 3 replaced (1 MB) · 1 removed".</summary>
    private static string? CountsOf(IReadOnlyList<PreviewRow> rows, IReadOnlyList<PreviewStep> steps)
    {
        List<string> parts = [];
        foreach (var (kind, act, word) in ((PreviewKind, PreviewAct?, string)[])
        [
            (PreviewKind.Copy, PreviewAct.Copy, Texts.PreviewCopied),
            (PreviewKind.Replace, PreviewAct.Replace, Texts.PreviewReplaced),
            (PreviewKind.Remove, PreviewAct.RemoveFile, Texts.PreviewRemoved),
            (PreviewKind.Ask, null, Texts.PreviewAsked),
            (PreviewKind.Compare, null, Texts.PreviewCompared),
            (PreviewKind.Skip, null, Texts.PreviewSkipped),
        ])
        {
            if (rows.Count(r => r.Kind == kind) is > 0 and var count)
            {
                var text = parts.Count > 0 ? $"{count:N0} {word}" : Texts.Format(
                    count == 1 ? Texts.PreviewCountOne : Texts.PreviewCountMany, count, word);
                parts.Add(act is null ? text : $"{text} ({SizeText.Of(steps.Where(s => s.Act == act).Sum(s => s.Size))})");
            }
        }

        if (rows.Count(r => r.Kind == PreviewKind.Other) is > 0 and var others)
        {
            parts.Add(Texts.Format(Texts.PreviewOthers, others));
        }

        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    private static string? AsksOf(RunPreview result, CardSetup setup, Func<Side, string> nameOf)
    {
        var what = result switch
        {
            { State: not PreviewState.Asks } => null,
            { First: { } first } => Texts.Format(Texts.PreviewAsksFirst, nameOf(Side.B), first.Replaced.Count, first.Removed.Count),
            { Match: { } match } => Texts.Format(
                Texts.PreviewAsksMatch, match.Same.Count, nameOf(Side.A), match.OnlyOnA.Count, nameOf(Side.B), match.OnlyOnB.Count,
                match.Different.Count),
            _ => string.Join(' ', result.Large.Select(l => LargeChangeViewModel.WhatOf(l, nameOf(l.Arose)))),
        };
        return what is null ? null : $"{what} {(setup.IsSame ? Texts.PreviewAsksBoth : Texts.PreviewAsks)}";
    }

    private static string? MoreOf(IReadOnlyList<PreviewRow> rows, RunPreview result, Func<Side, string> nameOf)
    {
        List<string> parts = [.. result.Room.Select(r => Texts.Format(Texts.PreviewRoomNeeded, nameOf(r.Side), SizeText.Of(r.Needed)))];
        if (rows.Any(r => r.Kind == PreviewKind.Compare))
        {
            parts.Insert(0, Texts.PreviewComparedAbout);
        }

        return parts.Count == 0 ? null : string.Join(' ', parts);
    }
}
