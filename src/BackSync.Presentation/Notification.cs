using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>What the user may be told about beside the clock; nothing else is on the list (UXR-GEN-004.C1).</summary>
public enum NotificationKind
{
    /// <summary>A question is waiting.</summary>
    Question,

    /// <summary>A backup is late or has a problem.</summary>
    LateOrProblem,

    /// <summary>A drive was away and is up to date again.</summary>
    CaughtUp,

    CanBeUnplugged,

    /// <summary>Everything has been paused for a day (SCR-HOME-01.E6).</summary>
    Paused,

    /// <summary>A drive or network place has not been checked for 6 months (R-HLT-003.C6).</summary>
    NotChecked,
}

/// <summary>One notification of Windows (SCR-HOME-02.E3).</summary>
/// <param name="About">What a click opens: the first question, or the id of the backup or drive.</param>
public sealed record Notification(NotificationKind Kind, string Title, string Text, object? About = null)
{
    // What a notification of Windows can hold.
    internal const int LongestTitle = 63;
    internal const int LongestText = 255;

    /// <summary>All questions of one run together (C3), or null when there are none.</summary>
    /// <param name="held">The backups that wait for an answer, for their first run or a large change.</param>
    /// <param name="original">The first folder of the task; each of the others is that of its run.</param>
    public static Notification? ForQuestions(IReadOnlyList<SyncQuestion> questions, IReadOnlyList<DestinationRun> held, CardSetup setup, string original)
    {
        if (questions.Count + held.Count == 0)
        {
            return null;
        }

        var first = questions.Count > 0 ? NameOf(questions[0].Path) : held[0].Folder;
        object about = questions.Count > 0 ? questions[0] : held[0].LinkId;
        if (questions.Count + held.Count > 1)
        {
            return ForMany(questions.Count + held.Count, first, about);
        }

        if (held is [{ Result.Large: [var change, ..] }])
        {
            var what = change.Changed == 0 ? Texts.NotifyLargeGone : change.Gone == 0 ? Texts.NotifyLargeChanged : Texts.NotifyLargeBoth;
            var files = LargeChangeViewModel.FilesOf(change.Files.Count);
            var (arose, other) = change.Arose == Side.A ? (original, held[0].Folder) : (held[0].Folder, original);
            what = what.Replace("{1}", files, StringComparison.Ordinal)
                .Replace("{2}", setup.Changed(Shorten(other, LongestText / 3)), StringComparison.Ordinal);
            return Of(NotificationKind.Question, setup.Pick(Texts.NotifyHeldTitle, Texts.NotifyHeldTitleSame), what, arose, about);
        }

        var (title, text) = questions.Count == 0 ? (setup.Pick(Texts.NotifyHeldTitle, Texts.NotifyHeldTitleSame), setup.Pick(Texts.NotifyHeld, Texts.NotifyMatch))
            : questions[0].Kind == QuestionKind.TwoVersions ? (Texts.NotifyTwoVersionsTitle, Texts.NotifyTwoVersions)
            : (Texts.NotifyChangedAndDeletedTitle, Texts.NotifyChangedAndDeleted);
        return Of(NotificationKind.Question, title, text, first, about);
    }

    /// <summary>What only the user can tell about drives, or null when there is nothing to ask.</summary>
    public static Notification? ForDrives(IReadOnlyList<DriveQuestion> questions) => questions switch
    {
        [] => null,
        [var one] => Of(
            NotificationKind.Question, one.Kind == DriveQuestionKind.Twins ? Texts.DriveTitleTwins : Texts.DriveTitleUnsure,
            Texts.NotifyDrive, one.Drive.Name, one),
        [var first, ..] => ForMany(questions.Count, first.Drive.Name, first),
    };

    public static Notification ForProblem(Guid link, string folder, CardSetup setup) =>
        Of(NotificationKind.LateOrProblem, setup.Pick(Texts.NotifyProblemTitle, Texts.NotifyProblemTitleSame, Texts.NotifyCheckpointTitle),
            (setup.IsCheckpoint ? Texts.NotifyCheckpoint : Texts.NotifyProblem).Text, folder, link);

    public static Notification ForCaughtUp(Guid link, string folder) =>
        Of(NotificationKind.CaughtUp, "{0}", Texts.NotifyCaughtUp, folder, link);

    public static Notification ForUnplugged(Guid drive, string name) =>
        Of(NotificationKind.CanBeUnplugged, "{0}", Texts.UnplugDone, name, drive);

    public static Notification ForNotChecked(Guid target, string name) =>
        Of(NotificationKind.NotChecked, Texts.NotifyNotCheckedTitle, Texts.NotifyNotChecked, name, target);

    public static Notification ForPaused() => new(NotificationKind.Paused, Texts.NotifyPausedTitle, Texts.NotifyPaused);

    /// <summary>Shortens a path in its middle: the drive is at the start and the name at the end.</summary>
    internal static string Shorten(string path, int longest) =>
        path.Length <= longest ? path : $"{path[..3]}…{path[^(longest - 4)..]}";

    private static Notification ForMany(int count, string first, object about) =>
        Of(NotificationKind.Question, Texts.Format(Texts.NotifyManyTitle, count), Texts.NotifyMany, first, about);

    private static Notification Of(NotificationKind kind, string title, string text, string name, object about) =>
        new(kind, Fill(title, name, LongestTitle), Fill(text, name, LongestText), about);

    private static string Fill(string text, string name, int longest) =>
        Texts.Format(text, Shorten(name, longest - Texts.Format(text, "").Length));

    private static string NameOf(string path) => path[(path.LastIndexOfAny(['/', '\\']) + 1)..];
}
