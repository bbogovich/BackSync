namespace BackSync.Core;

/// <summary>One thing that a run would do.</summary>
public enum PreviewAct
{
    CreateFolder,
    Copy,
    Replace,

    /// <summary>The contents are equal; the file only gets the time of the other.</summary>
    SetTime,

    /// <summary>
    /// Both sides hold a new file of the same size. Only reading them tells whether they are equal, which the run does:
    /// then nothing is changed, or the user is asked.
    /// </summary>
    Compare,
    RemoveFile,
    RemoveFolder,
}

/// <summary>One step of a run that has not taken place.</summary>
/// <param name="Path">As it is spelled where the change would be.</param>
/// <param name="Side">Where the change would be; <see cref="PreviewAct.Compare"/> makes none.</param>
/// <param name="Size">Of the new contents, or of the file that would be removed.</param>
public sealed record PreviewStep(PreviewAct Act, string Path, Side Side, long Size);

/// <summary>The room that the copies to one side take, at the most.</summary>
/// <param name="Missing">Without this much more room the run does nothing.</param>
public sealed record PreviewRoom(Side Side, long Needed, long Missing);

public enum PreviewState
{
    /// <summary>It is known what a run would do.</summary>
    Known,

    /// <summary>A run would do nothing before the user has answered: one of the three questions of the preview is set.</summary>
    Asks,

    /// <summary>One of the folders could not be looked at.</summary>
    Away,

    /// <summary>The user, or a drive that is let go, ended the look before anything was known.</summary>
    Stopped,
}

/// <summary>What a run would do now, from the plan of the run itself (R-RUN-003). It is never carried out.</summary>
public sealed record RunPreview(PreviewState State)
{
    /// <summary>In the order of the run. Empty while the run would ask first.</summary>
    public IReadOnlyList<PreviewStep> Steps { get; init; } = [];

    /// <summary>What would be left as it is.</summary>
    public IReadOnlyList<SkippedPath> Skipped { get; init; } = [];

    /// <summary>The files that the user would be asked about, or is asked about already. The run goes on without them.</summary>
    public IReadOnlyList<SyncQuestion> Questions { get; init; } = [];

    /// <summary>For each side that gets copies.</summary>
    public IReadOnlyList<PreviewRoom> Room { get; init; } = [];

    /// <summary>The first run of a backup would ask about these files.</summary>
    public HeldChanges? First { get; init; }

    /// <summary>The first match of two folders would ask what to do with their differences.</summary>
    public MatchComparison? Match { get; init; }

    /// <summary>Not empty when a run would ask about large changes.</summary>
    public IReadOnlyList<LargeChange> Large { get; init; } = [];

    /// <summary>The most that is missing on a side; the run would do nothing then.</summary>
    public long MissingBytes => Room.Select(r => r.Missing).DefaultIfEmpty().Max();
}
