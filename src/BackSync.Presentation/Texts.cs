using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace BackSync.Presentation;

/// <summary>Every visible text; the wording is in Texts.resx.</summary>
public static class Texts
{
    private static readonly ResourceManager Catalogue = new(typeof(Texts));

    public static string AppName => Get();
    public static string HomeTitle => Get();
    public static string HomeTitleAllWell => Get();
    public static string TaskName => Get();
    public static string TaskPurpose => Get();
    public static string TaskReplaces => Get();
    public static string OriginalLabel => Get();
    public static string BackupLabel => Get();
    public static string UpdateNow => Get();
    public static string StatusChecking => Get();
    public static string StatusCopying => Get();
    public static string StatusCheckedOn => Get();
    public static string StatusExceptSome => Get();
    public static string StatusLate => Get();
    public static string StatusNoBackupYet => Get();
    public static string StatusPaused => Get();
    public static string MessageNeverRun => Get();
    public static string MessageStopped => Get();
    public static string MessageFailedBefore => Get();
    public static string MessageHeldBefore => Get();
    public static string MessageSkippedBefore => Get();
    public static string LateBackup => Get();
    public static string LateNever => Get();
    public static string DaysOne => Get();
    public static string DaysMany => Get();
    public static string LateNextStep => Get();
    public static string LateNextStepOriginal => Get();
    public static string LateNextStepBackup => Get();
    public static string LateNextStepBoth => Get();
    public static string LateNextStepRunning => Get();
    public static string ReminderTitle => Get();
    public static string StatusUpToDate => Get();
    public static string StatusCheckedAt => Get();
    public static string StatusLastSuccess => Get();
    public static string StatusExceptOne => Get();
    public static string StatusExceptMany => Get();
    public static string StatusProblem => Get();
    public static string StatusAway => Get();
    public static string MessageSkippedOne => Get();
    public static string MessageSkippedMany => Get();
    public static string MessageInUseOne => Get();
    public static string MessageInUseMany => Get();
    public static string InUseTriedAgain => Get();
    public static string InUseNextStep => Get();
    public static string MessageNoRoomOne => Get();
    public static string MessageNoRoomMany => Get();
    public static string MessageNoRoomToStart => Get();
    public static string MakeRoomOffer => Get();
    public static string MakeRoomFilesOne => Get();
    public static string MakeRoomFilesMany => Get();
    public static string MakeRoomButton => Get();
    public static string StatusNeedsYou => Get();
    public static string MessageHeld => Get();
    public static string HeldFilesOne => Get();
    public static string HeldFilesMany => Get();
    public static string HeldButton => Get();
    public static string MessageFolderMissing => Get();
    public static string MessageAwayOne => Get();
    public static string MessageAwayBoth => Get();
    public static string MessageUnexpected => Get();
    public static string NoticeStartedAgain => Get();
    public static string NoticeTooNew => Get();
    public static string NoticeUnavailable => Get();
    public static string MenuOpen => Get();
    public static string MenuUpdateAll => Get();
    public static string MenuStop => Get();
    public static string StopQuestion => Get();
    public static string StopExplanation => Get();
    public static string StopConfirm => Get();
    public static string StopCancel => Get();
    public static string ProgressName => Get();

    private static string Get([CallerMemberName] string name = "") =>
        Catalogue.GetString(name, CultureInfo.CurrentUICulture) ?? throw new MissingManifestResourceException(name);
}
