using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>What the texts about a task depend on.</summary>
/// <param name="KeepDays">For how long removed and replaced files are kept; 0 when they are not.</param>
/// <param name="Repeat">After how much time the next checkpoint is saved by itself; null when only on request.</param>
public sealed record CardSetup(string Name, TaskPurpose Purpose, int KeepDays, RepeatEvery? Repeat = null)
{
    /// <summary>Whether neither folder is the original: then nothing may be called the backup.</summary>
    public bool IsSame => Purpose == TaskPurpose.Same;

    /// <summary>Whether it saves checkpoints: then nothing is brought up to date.</summary>
    public bool IsCheckpoint => Purpose == TaskPurpose.Checkpoint;

    /// <summary>What the button that runs the task is called.</summary>
    internal string UpdateText => IsCheckpoint ? Texts.SaveOneNow : Texts.UpdateNow;

    internal T Pick<T>(T backup, T same) => IsSame ? same : backup;

    internal T Pick<T>(T backup, T same, T checkpoint) => IsCheckpoint ? checkpoint : Pick(backup, same);

    /// <summary>A text that names the button, with the name it has for this task.</summary>
    internal string WithButton(string text) =>
        IsCheckpoint ? text.Replace(Texts.UpdateNow, Texts.SaveOneNow, StringComparison.Ordinal) : text;

    /// <summary>What to call the folder that would be changed, inside a sentence.</summary>
    internal string Changed(string folder) => Pick(Texts.TheBackup, $"“{folder}”");
}

/// <summary>The sentences about what a task does (DLG-SETUP-05, SCR-HOME-01.E2).</summary>
public static class TaskTexts
{
    public static string PurposeOf(TaskPurpose purpose) => purpose switch
    {
        TaskPurpose.Same => Texts.PurposeSame,
        TaskPurpose.Checkpoint => Texts.PurposeCheckpoint,
        _ => Texts.PurposeBackup,
    };

    /// <summary>What a purpose does, for who has to choose one.</summary>
    internal static string AboutOf(TaskPurpose purpose) => purpose switch
    {
        TaskPurpose.Same => Texts.PurposeSameAbout,
        TaskPurpose.Checkpoint => Texts.PurposeCheckpointAbout,
        _ => Texts.PurposeBackupAbout,
    };

    /// <summary>What happens to files that the user deletes.</summary>
    public static string DeletedOf(CardSetup setup) => setup.IsCheckpoint ? Texts.DeletedCheckpoint : Kept(
        setup.KeepDays, setup.Pick(Texts.DeletedBackup, Texts.DeletedSame), setup.Pick(Texts.DeletedBackupNotKept, Texts.DeletedSameNotKept));

    /// <summary>What the card on Home says about changed and deleted files.</summary>
    internal static string RulesOf(CardSetup setup) => setup.IsCheckpoint ? Texts.CardRulesCheckpoint : Texts.Format(
        setup.Pick(Texts.CardRulesBackup, Texts.CardRulesSame), Kept(setup.KeepDays, Texts.CardKept, Texts.CardNotKept));

    /// <summary>The first text with the days, or the second when nothing is kept.</summary>
    internal static string Kept(int days, string kept, string notKept) => days > 0 ? Texts.Format(kept, days) : notKept;
}
