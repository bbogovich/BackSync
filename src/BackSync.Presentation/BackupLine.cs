using System.ComponentModel;
using System.Windows.Input;
using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>One destination of the task on Home, with its own status, message and answer (SCR-HOME-01.E2, R-BAK-002.C1).</summary>
public sealed class BackupLine : INotifyPropertyChanged, IDisposable
{
    private readonly TaskCard _card;
    private readonly RelayCommand _answer;
    private readonly InUseRetries _retries;
    private DestinationFacts? _known;
    private RunResult? _result;
    private bool _hasBroken;
    private IReadOnlyList<SkippedPath> _waitForPower = [];
    private bool _wasAway;
    private Action? _agree;
    private bool _hasPutBack;

    internal BackupLine(TaskCard card, Guid id, string folder)
    {
        _card = card;
        Id = id;
        Folder = folder;
        _retries = new InUseRetries(card.Time, () => card.TryAgain?.Invoke(id));
        _answer = new RelayCommand(() => _ = AnswerAsync(), () => AnswerText is not null && _card.CanRun);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Folder { get; private set; }

    public LinkStatus Status { get; private set; }

    /// <summary>The status in words.</summary>
    public string StatusText { get; private set; } = "";

    /// <summary>Whether there are other destinations, so that this one needs its own status beside that of the task.</summary>
    public bool IsOneOfSeveral => _card.Backups.Count > 1;

    /// <summary>What happened, to what, and what to do; null when nothing needs the user.</summary>
    public string? Message { get; private set; }

    /// <summary>
    /// What the button under the message does, or null when there is nothing to answer: it deletes files set aside
    /// (R-CPY-002.C5), replaces and removes files of the backup folder on the first run (R-BAK-001.C7), or opens the
    /// sign-in of Windows (R-PLC-003.C6). Of a large change it opens the question (R-SAF-002).
    /// </summary>
    public string? AnswerText { get; private set; }

    public ICommand AnswerCommand => _answer;

    /// <summary>The link, or empty while the folders could not be set up.</summary>
    public Guid Id { get; }

    /// <summary>What is shown is worked out from; null when it cannot be read.</summary>
    internal LinkFacts? Facts { get; private set; }

    /// <summary>What the last run left as it was, as far as this session knows (SCR-TASK-01.E5).</summary>
    internal IReadOnlyList<SkippedPath> Skipped => _known?.Facts.LastRun is null ? [] : _result?.Skipped ?? [];

    /// <summary>Whether the run that is going on is done with this destination.</summary>
    internal bool HasEnded { get; set; }

    /// <summary>Whether the run before the one that is going on, or that has just ended, had failed.</summary>
    internal bool HadFailed { get; private set; }

    /// <summary>What the attention bar says while the backup is late, otherwise null.</summary>
    internal string? LateNotice { get; private set; }

    /// <summary>What a run would remove or replace, while that waits for the user and can be answered.</summary>
    internal LargeChange? Large { get; private set; }

    /// <summary>What the attention bar says about it, otherwise null.</summary>
    internal string? LargeNotice => Large is null ? null
        : $"{LargeChangeViewModel.WhatOf(Large, AroseIn(Large))} {LargeChangeViewModel.StillThere(_card.Setup, OtherThan(Large))}";

    /// <summary>What the first run has found in two folders that are to be kept the same, while it waits for the answer.</summary>
    internal MatchComparison? Match { get; private set; }

    /// <summary>
    /// Does what the button under the message says, then runs the backup. A question about a large change is only opened.
    /// </summary>
    public Task AnswerAsync()
    {
        if (!_answer.CanExecute(null))
        {
            return Task.CompletedTask;
        }

        return _card.OpenQuestion(Id) || _card.OpenMatch(Id) ? Task.CompletedTask : _card.RunAsync(_agree);
    }

    public void Dispose() => _retries.Dispose();

    /// <summary>A run starts.</summary>
    internal void Begin(bool isRetry)
    {
        HadFailed = _hasBroken || _known?.Facts.LastRun?.Outcome == RunOutcome.Failed;
        (HasEnded, _hasPutBack) = (false, false);
        if (!isRetry)
        {
            _retries.RunRequested();
        }
    }

    /// <summary>The run that starts puts files back first; what is left then could not be put back.</summary>
    internal void PutsBack() => _hasPutBack = true;

    internal void Take(DestinationFacts? facts)
    {
        _known = facts;
        Folder = facts?.Folder ?? Folder;
        _wasAway |= facts?.Facts.Away.Any(a => a.Folder == Folder && a.State is PlaceState.Away or PlaceState.Released) == true;
    }

    /// <summary>Whether the folder was away and is up to date with this run; true only once.</summary>
    internal bool HasCaughtUp(DestinationRun run)
    {
        var hasCaughtUp = _wasAway && run.Result?.Outcome == RunOutcome.Complete;
        _wasAway &= !hasCaughtUp;
        return hasCaughtUp;
    }

    internal void End(DestinationRun run)
    {
        HasEnded = true;
        _hasBroken = run.Result is null;

        // A run that was not started leaves the one before as the last.
        if (run.Result?.Outcome != RunOutcome.NotStarted)
        {
            _result = run.Result;
        }

        // A checkpoint is put off as a whole, so nothing of it is stored (R-CHK-002.C6).
        _waitForPower = run.Result is { Outcome: RunOutcome.NotStarted, Skipped: [{ Reason: SkipReason.SavesPower }, ..] skipped } ? skipped : [];

        // To try the files again would save another whole checkpoint.
        _retries.RunEnded(_card.Setup.IsCheckpoint ? null : run.Result);
    }

    /// <summary>An error ended the run before this destination was done.</summary>
    internal void Break()
    {
        (_hasBroken, _result) = (true, null);
        _retries.RunEnded(null);
    }

    internal void Show(bool isRunning)
    {
        var facts = Facts = _known?.Facts is { } known
            ? known with { IsRunning = isRunning, HasBroken = known.HasBroken || _hasBroken } : null;
        Status = facts is null ? LinkStatus.Problem : LinkHealth.StatusOf(facts, _card.Now);
        StatusText = Status == LinkStatus.Working ? _card.Progress : TextOf(Status, facts);

        // While it waits for its turn there is nothing to do about the run before.
        (Large, Match) = (null, null);
        (Message, AnswerText, _agree) = !_card.HasRun || (_card.IsRunning && !HasEnded) ? default : Explain(facts);
        Message = Message is null ? null : _card.Setup.WithButton(Message);
        LateNotice = facts is not null && !facts.IsPaused && LinkHealth.IsLate(facts, _card.Now)
            ? LateText(facts, _card.OriginalFolder, Folder) : null;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null)); // every property
    }

    internal void RaiseCanExecuteChanged() => _answer.RaiseCanExecuteChanged();

    /// <summary>The status in words, with the time of the last complete check or, when that is no news, of the last success.</summary>
    private string TextOf(LinkStatus status, LinkFacts? facts)
    {
        if (_card.Setup.IsCheckpoint && status is LinkStatus.UpToDate or LinkStatus.UpToDateExcept)
        {
            return CheckpointText(facts!);
        }

        var word = status switch
        {
            LinkStatus.NeedsYou => Texts.StatusNeedsYou,
            LinkStatus.NoBackupYet => _card.Setup.Pick(Texts.StatusNoBackupYet, Texts.StatusNoUpdateYet, Texts.StatusNoCheckpointYet),
            LinkStatus.Late => Texts.StatusLate,
            LinkStatus.UpToDateExcept => facts?.LastRun?.Skipped switch
            {
                null => Texts.StatusExceptSome,
                1 => Texts.StatusExceptOne,
                { } count => Texts.Format(Texts.StatusExceptMany, count),
            },
            LinkStatus.Paused => Texts.StatusPaused,
            LinkStatus.Away => Texts.StatusAway,
            LinkStatus.UpToDate => Texts.StatusUpToDate,
            _ => Texts.StatusProblem,
        };
        if (status is LinkStatus.UpToDate or LinkStatus.UpToDateExcept && (facts?.LastRun?.EndedUtc ?? facts?.LastSuccessUtc) is { } ended)
        {
            var local = _card.Local(ended);
            return Texts.Format(local.Date == _card.Local(_card.Now).Date ? Texts.StatusCheckedAt : Texts.StatusCheckedOn, word, local);
        }

        return facts?.LastSuccessUtc is { } success
            ? Texts.Format(_card.Setup.IsCheckpoint ? Texts.StatusCheckpointBefore : Texts.StatusLastSuccess, word, _card.Local(success)) : word;
    }

    /// <summary>When the last checkpoint was saved, and whether it lacks files. "Up to date" would promise more than it is.</summary>
    private string CheckpointText(LinkFacts facts)
    {
        if ((facts.LastRun?.EndedUtc ?? facts.LastSuccessUtc) is not { } ended)
        {
            return Texts.StatusNoCheckpointYet;
        }

        var local = _card.Local(ended);
        var text = Texts.Format(local.Date == _card.Local(_card.Now).Date ? Texts.StatusCheckpointToday : Texts.StatusCheckpointOn, local);
        return facts.LastRun switch
        {
            not { Outcome: RunOutcome.CompleteWithSkips } => text,
            { Skipped: null } => Texts.Format(Texts.StatusWithoutSome, text),
            { Skipped: 1 } => Texts.Format(Texts.StatusWithoutOne, text),
            { Skipped: var count } => Texts.Format(Texts.StatusWithoutMany, text, count),
        };
    }

    /// <summary>What happened and what to do, with the answer that can be given to it.</summary>
    private (string? Message, string? AnswerText, Action? Agree) Explain(LinkFacts? facts)
    {
        if (facts is null || facts.HasBroken)
        {
            return (Either(Texts.MessageUnexpected, Texts.MessageCheckpointUnexpected, Texts.CheckpointNextUnexpected).With(Folder), null, null);
        }

        if (facts.Away.Count > 0)
        {
            return ExplainAway(facts.Away);
        }

        if (_waitForPower.Count > 0 && IsRepeated)
        {
            return (_waitForPower.Count == 1
                ? Texts.MessageCheckpointPowerOne.With(_waitForPower[0].Path)
                : Texts.MessageCheckpointPowerMany.With(_waitForPower.Count, _waitForPower[0].Path), null, null);
        }

        // The result of this session says more than what is stored of it.
        return (facts.LastRun?.Outcome, _result) switch
        {
            (null, _) => (facts.LastSuccessUtc is null ? NeverRun() : null, null, null),
            (RunOutcome.Complete, _) => default,
            (RunOutcome.CompleteWithSkips, { Skipped.Count: > 0 } result) => (Explain(result.Skipped), null, null),
            (RunOutcome.CompleteWithSkips, _) => (Either(Texts.MessageSkippedBefore, Texts.MessageCheckpointBefore).With(Folder), null, null),
            (RunOutcome.Held, _) when _known!.IsLargeHeld => ExplainLarge(_known.Large),
            (RunOutcome.Held, { Held: { } held }) => ExplainHeld(held),
            (RunOutcome.Held, _) when _card.Setup.IsSame => ExplainMatch(_result?.Comparison),
            (RunOutcome.Held, _) => (Texts.MessageHeldBefore.With(Folder), null, null),
            (RunOutcome.Failed, { MissingBytes: > 0 } result) => ExplainNoRoom(result),
            (RunOutcome.Failed, { Outcome: RunOutcome.Failed }) => (Either(Texts.MessageFolderMissing, Texts.MessageCheckpointMissing, Texts.CheckpointNextMissing).With(_card.OriginalFolder, Folder), null, null),
            (RunOutcome.Failed, _) => (Either(Texts.MessageFailedBefore, Texts.MessageCheckpointFailed, Texts.CheckpointNextFailed).With(Folder), null, null),
            _ => (Either(Texts.MessageStopped, Texts.MessageCheckpointStopped, Texts.CheckpointNextStopped).With(Folder), null, null),
        };
    }

    /// <summary>Whether checkpoints are saved by themselves; a pause holds that back.</summary>
    private bool IsRepeated => _card.Setup.Repeat is not null && _known?.Facts.IsPaused != true;

    /// <param name="next">What to do about a checkpoint that is tried again by itself.</param>
    private ProblemText Either(ProblemText update, ProblemText checkpoint, string? next = null) =>
        !_card.Setup.IsCheckpoint ? update : next is not null && IsRepeated ? checkpoint with { Do = next } : checkpoint;

    private (string? Message, string? AnswerText, Action? Agree) ExplainAway(IReadOnlyList<AwayFolder> away)
    {
        if (away.All(a => a.State == PlaceState.Away))
        {
            return (away.Count > 1
                ? Either(Texts.MessageAwayBoth, Texts.MessageAwayBoth, Texts.CheckpointNextAwayBoth).With(away[0].Folder, away[1].Folder)
                : Either(Texts.MessageAwayOne, Texts.MessageAwayOne, Texts.CheckpointNextAwayOne).With(away[0].Folder), null, null);
        }

        var message = string.Join("\n\n", away.Select(a =>
            (a.State switch
            {
                PlaceState.Locked => Texts.MessageLocked,
                PlaceState.SignInNeeded => Texts.MessageSignIn,
                PlaceState.Blocked => Texts.MessageBlocked,
                PlaceState.Unsure => Texts.MessageUnsure,
                PlaceState.Released => Texts.MessageReleased,
                _ => Texts.MessageAwayPart,
            }).With(a.Folder)));
        return _card.SignIn is not null && away.FirstOrDefault(a => a.State == PlaceState.SignInNeeded) is { } refused
            ? (message, Texts.SignInButton, () => _card.SignIn(refused.Folder))
            : (message, null, null);
    }

    private string LateText(LinkFacts facts, string original, string backup)
    {
        var days = LinkHealth.DaysWithoutSuccess(facts, _card.Now);
        var setup = _card.Setup;
        var next = facts.IsRunning ? setup.Pick(Texts.LateNextStepRunning, Texts.LateNextStepRunning, Texts.LateNextCheckpointRunning)
            : facts.Away.Any(a => a.State is not (PlaceState.Away or PlaceState.Released)) ? null // the message of the task says more
            : facts.Away.Count > 1 ? setup.Pick(Texts.LateNextStepBoth, Texts.LateNextStepBoth, Texts.LateNextCheckpointBoth)
            : facts.Away.Count > 0 && setup.IsSame ? Texts.LateNextStepOne
            : facts.Away.Any(a => a.Folder == _card.OriginalFolder) ? setup.Pick(Texts.LateNextStepOriginal, Texts.LateNextStepOriginal, Texts.LateNextCheckpointOriginal)
            : facts.Away.Count > 0 ? setup.Pick(Texts.LateNextStepBackup, Texts.LateNextStepBackup, Texts.LateNextCheckpointPlace)
            : null;
        var text = facts.LastSuccessUtc is null
            ? setup.Pick(Texts.LateNever, Texts.LateNeverSame, Texts.LateNeverCheckpoint)
            : setup.Pick(Texts.LateBackup, Texts.LateSame, Texts.LateCheckpoint);
        return (next is null ? text : text with { Do = next }).With(
            original, backup, days == 1 ? Texts.DaysOne : Texts.Format(Texts.DaysMany, days));
    }

    /// <summary>The sentence of the attention bar, with long folder names shortened so that the next step is not cut off.</summary>
    internal string ReminderText()
    {
        var facts = Facts!;
        var longest = (Notification.LongestText - LateText(facts, "", "").Length) / 2;
        return LateText(facts, Notification.Shorten(_card.OriginalFolder, longest), Notification.Shorten(Folder, longest));
    }

    /// <summary>Why items were skipped: exactly when all have one reason that is known, otherwise what it may be.</summary>
    private string Explain(IReadOnlyList<SkippedPath> skipped)
    {
        // What has to be changed in the original is told for itself (R-CPY-003.C1, C5); it never settles by waiting.
        // What waits for power needs nobody.
        SkipReason[] own = [SkipReason.TooLarge, SkipReason.NameNotAllowed, SkipReason.SavesPower];
        return string.Join("\n\n", skipped.GroupBy(s => Array.IndexOf(own, s.Reason)).Select(g => ExplainAlike([.. g])));
    }

    private string ExplainAlike(IReadOnlyList<SkippedPath> skipped)
    {
        var first = skipped[0].Path;
        if (skipped.All(s => s.Reason == SkipReason.InUse))
        {
            var text = skipped.Count == 1
                ? Either(Texts.MessageInUseOne, Texts.MessageCheckpointInUseOne) : Either(Texts.MessageInUseMany, Texts.MessageCheckpointInUseMany);
            text = IsTriedAgain ? text with { Do = Texts.InUseTriedAgain } : text;
            return skipped.Count == 1 ? text.With(first) : text.With(skipped.Count, first);
        }

        if (skipped.All(s => s.Reason == SkipReason.NoRoom))
        {
            return skipped.Count == 1
                ? Texts.MessageNoRoomOne.With(first, FullFolder)
                : Texts.MessageNoRoomMany.With(skipped.Count, first, FullFolder);
        }

        if (skipped[0].Reason == SkipReason.TooLarge)
        {
            return skipped.Count == 1
                ? Either(Texts.MessageTooLargeOne, Texts.MessageCheckpointTooLargeOne).With(first, FullFolder)
                : Either(Texts.MessageTooLargeMany, Texts.MessageCheckpointTooLargeMany).With(skipped.Count, first, FullFolder);
        }

        if (skipped[0].Reason == SkipReason.SavesPower)
        {
            return skipped.Count == 1
                ? Texts.MessageSavesPowerOne.With(first)
                : Texts.MessageSavesPowerMany.With(skipped.Count, first);
        }

        if (skipped[0].Reason == SkipReason.NameNotAllowed)
        {
            return skipped.Count == 1
                ? Texts.MessageNameOne.With(first, NameFaultOf(first))
                : Texts.MessageNameMany.With(skipped.Count, first, NameFaultOf(first));
        }

        return skipped.Count == 1
            ? Either(Texts.MessageSkippedOne, Texts.MessageCheckpointSkippedOne).With(first)
            : Either(Texts.MessageSkippedMany, Texts.MessageCheckpointSkippedMany).With(skipped.Count, first);
    }

    /// <summary>Whether files in use are tried again by themselves; a pause holds that back.</summary>
    internal bool IsTriedAgain => _retries.IsWaiting && _card.TryAgain is not null && Facts?.IsPaused != true;

    internal static string NameFaultOf(string path) => WindowsNames.Find(path) switch
    {
        { Fault: NameFault.Character } problem => Texts.Format(Texts.NameFaultCharacter, problem.Detail),
        { Fault: NameFault.Reserved } problem => Texts.Format(Texts.NameFaultReserved, problem.Detail),
        { Fault: NameFault.Invisible } => Texts.NameFaultInvisible,
        _ => Texts.NameFaultEnding,
    };

    private (string? Message, string? AnswerText, Action? Agree) ExplainNoRoom(RunResult result)
    {
        var message = Either(Texts.MessageNoRoomToStart, Texts.MessageCheckpointNoRoom, Texts.CheckpointNextNoRoom).With(FullFolder, SizeText.Of(result.MissingBytes));
        if (_card.DeleteKept is not { } delete || result.Offer.Count == 0)
        {
            return (message, null, null);
        }

        var files = result.Offer.Count == 1 ? Texts.MakeRoomFilesOne : Texts.Format(Texts.MakeRoomFilesMany, result.Offer.Count);
        message += " " + Texts.Format(Texts.MakeRoomOffer, files, SizeText.Of(result.Offer.Sum(f => f.Size)));
        return (message, Texts.Format(Texts.MakeRoomButton, files), () => delete(Id, result.Offer));
    }

    private string NeverRun() => _card.Setup.IsCheckpoint
        ? Either(Texts.MessageCheckpointNever, Texts.MessageCheckpointNever, Texts.CheckpointNextNever).With(Folder) : _card.Setup.IsSame
        ? Texts.MessageNeverRunSame.With(_card.OriginalFolder, Folder) : Texts.MessageNeverRun.With(Folder);

    /// <summary>The folder whose drive is too small. Of two that are kept the same it can be either.</summary>
    private string FullFolder => _card.Setup.IsSame ? Texts.Format(Texts.EitherFolder, _card.OriginalFolder, Folder) : $"“{Folder}”";

    private string AroseIn(LargeChange change) => _card.SideOf(this, change.Arose);

    private string OtherThan(LargeChange change) => _card.SideOf(this, change.Arose == Side.A ? Side.B : Side.A);

    /// <param name="comparison">Null after a restart: it is not stored, so the folders are compared again.</param>
    private (string? Message, string? AnswerText, Action? Agree) ExplainMatch(MatchComparison? comparison)
    {
        if (comparison is null || _card.MatchWith is null)
        {
            return (Texts.MessageMatchBefore.With(_card.OriginalFolder, Folder), null, null);
        }

        Match = comparison;
        return (Texts.MessageMatch.With(_card.OriginalFolder, Folder), Texts.MatchOpen, null);
    }

    /// <param name="change">Null after a restart, until BackSync has looked.</param>
    private (string? Message, string? AnswerText, Action? Agree) ExplainLarge(LargeChange? change)
    {
        if (change is null || _card.Large is null)
        {
            return (Texts.MessageLargeBefore.With(_card.Setup.Pick($"“{_card.OriginalFolder}”", FullFolder)), null, null);
        }

        Large = change;
        var message = Texts.MessageLarge.With(LargeChangeViewModel.WhatOf(change, AroseIn(change)), OtherThan(change));
        if (_hasPutBack)
        {
            var files = LargeChangeViewModel.FilesOf(change.Files.Count);
            message = $"{Texts.MessageNotPutBack.With(files, change.Files[0].Old.Path)}\n\n{message}";
        }

        return (message, Texts.LargeOpen, null);
    }

    private (string? Message, string? AnswerText, Action? Agree) ExplainHeld(HeldChanges held)
    {
        var files = held.Count == 1 ? Texts.HeldFilesOne : Texts.Format(Texts.HeldFilesMany, held.Count);
        var message = Texts.MessageHeld.With(Folder, files, held.Replaced.Count, held.Removed.Count,
            TaskTexts.Kept(_card.Setup.KeepDays, Texts.KeptIn, Texts.KeptNot));
        return (message, _card.AgreeTo is null ? null : Texts.Format(Texts.HeldButton, files), () => _card.AgreeTo?.Invoke(Id, held));
    }
}
