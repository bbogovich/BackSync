using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>What the texts about a task depend on.</summary>
/// <param name="KeepDays">For how long removed and replaced files are kept; 0 when they are not.</param>
public sealed record CardSetup(string Name, TaskPurpose Purpose, int KeepDays)
{
    /// <summary>Whether neither folder is the original: then nothing may be called the backup.</summary>
    public bool IsSame => Purpose == TaskPurpose.Same;

    internal T Pick<T>(T backup, T same) => IsSame ? same : backup;

    /// <summary>What to call the folder that would be changed, inside a sentence.</summary>
    internal string Changed(string folder) => Pick(Texts.TheBackup, $"“{folder}”");
}

/// <summary>The sentences about what a task does (DLG-SETUP-05, SCR-HOME-01.E2).</summary>
public static class TaskTexts
{
    public static string PurposeOf(TaskPurpose purpose) => purpose == TaskPurpose.Same ? Texts.PurposeSame : Texts.PurposeBackup;

    /// <summary>What happens to files that the user deletes.</summary>
    public static string DeletedOf(CardSetup setup) => Kept(
        setup.KeepDays, setup.Pick(Texts.DeletedBackup, Texts.DeletedSame), setup.Pick(Texts.DeletedBackupNotKept, Texts.DeletedSameNotKept));

    /// <summary>What the card on Home says about changed and deleted files.</summary>
    internal static string RulesOf(CardSetup setup) => Texts.Format(
        setup.Pick(Texts.CardRulesBackup, Texts.CardRulesSame), Kept(setup.KeepDays, Texts.CardKept, Texts.CardNotKept));

    /// <summary>The first text with the days, or the second when nothing is kept.</summary>
    internal static string Kept(int days, string kept, string notKept) => days > 0 ? Texts.Format(kept, days) : notKept;
}
