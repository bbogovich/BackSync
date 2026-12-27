namespace BackSync.Presentation;

/// <content>Starting with Windows (SCR-SET-01.E1), installing and removing (DLG-SET-03, DLG-SET-04).</content>
public static partial class Texts
{
    public static string StartName => Get();
    public static string StartOn => Get();
    public static string StartOff => Get();
    public static string StartOffInWindows => Get();
    public static string StartOpenWindows => Get();
    public static string StartElsewhere => Get();
    public static string StartLost => Get();
    public static string StartNotInstalled => Get();
    public static string StartOnlyInstalled => Get();
    public static ProblemText NoticeStartLost => Problem();
    public static ProblemText NoticeProgramMoved => Problem();
    public static string ProgramInstallTitle => Get();
    public static string ProgramInstallWhere => Get();
    public static string ProgramInstallStart => Get();
    public static string ProgramInstall => Get();
    public static string ProgramUpdateTitle => Get();
    public static string ProgramUpdateKeeps => Get();
    public static string ProgramUpdateStops => Get();
    public static string ProgramUpdateFails => Get();
    public static string ProgramUpdate => Get();
    public static string ProgramAgainTitle => Get();
    public static string ProgramAgainAbout => Get();
    public static string ProgramAgainHere => Get();
    public static string ProgramAgain => Get();
    public static string ProgramNewerTitle => Get();
    public static string ProgramNewerAbout => Get();
    public static string ProgramIncompleteTitle => Get();
    public static string ProgramIncompleteAbout => Get();
    public static string ProgramCopying => Get();
    public static string ProgramStopping => Get();
    public static string ProgramCancelled => Get();
    public static string ProgramDoneTitle => Get();
    public static string ProgramDoneStarts => Get();
    public static string ProgramDoneStartsNot => Get();
    public static string ProgramDoneNotOpened => Get();
    public static ProblemText ProgramBusyProblem => Problem();
    public static ProblemText ProgramFailedProblem => Problem();
    public static string RemoveTitle => Get();
    public static string RemoveNoBackups => Get();
    public static string RemoveKeeps => Get();
    public static string RemoveStops => Get();
    public static string RemoveData => Get();
    public static string RemoveDataAbout => Get();
    public static string RemoveNow => Get();
    public static string RemoveWorking => Get();
    public static string RemovedTitle => Get();
    public static string RemovedNoBackups => Get();
    public static string RemovedDataKept => Get();
    public static string RemovedDataDeleted => Get();
    public static string RemovedFolder => Get();
    public static ProblemText RemoveDataProblem => Problem();
    public static ProblemText RemoveFailedProblem => Problem();
}
