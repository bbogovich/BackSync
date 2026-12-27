using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A file that the last run left as it was, with the reason and what to do in words (SCR-TASK-01.E5).</summary>
public sealed record SkippedFile
{
    /// <param name="isTriedAgain">Whether files in use are tried again by themselves.</param>
    /// <param name="setup">The task: a checkpoint is saved again as a whole, and never brought up to date.</param>
    public SkippedFile(SkippedPath skipped, bool isTriedAgain, CardSetup setup)
    {
        Path = skipped.Path;
        Why = WhyOf(skipped);
        WhatToDo = setup.WithButton(skipped.Reason switch
        {
            SkipReason.Unreadable => Texts.SkipUnreadableDo,
            SkipReason.Link => Texts.SkipLinkDo,
            SkipReason.OnlineOnly => Texts.SkipOnlineOnlyDo,
            SkipReason.FileAndFolder => Texts.SkipFileAndFolderDo,
            SkipReason.CopyFailed => Texts.SkipCopyFailedDo,
            SkipReason.InUse => isTriedAgain ? Texts.SkipInUseAgain : Texts.SkipInUseDo,
            SkipReason.NoRoom => Texts.SkipNoRoomDo,
            SkipReason.SameName => Texts.SkipSameNameDo,
            SkipReason.ChangedSince => setup.IsCheckpoint ? Texts.SkipChangedCheckpoint : Texts.SkipChangedDo,
            SkipReason.RemoveFailed => Texts.SkipRemoveFailedDo,
            SkipReason.NameNotAllowed => Texts.SkipNameDo,
            SkipReason.SavesPower => Texts.SkipPowerDo,
            SkipReason.TooLarge => Texts.SkipTooLargeDo,
            _ => throw new ArgumentOutOfRangeException(nameof(skipped)),
        });
    }

    public string Path { get; }

    public string Why { get; }

    public string WhatToDo { get; }

    /// <summary>The row as one sentence, for screen readers.</summary>
    public string Announcement => $"{Path}. {Why} {WhatToDo}";

    internal static string WhyOf(SkippedPath skipped) => skipped.Reason switch
    {
        SkipReason.Unreadable => Texts.SkipUnreadable,
        SkipReason.Link => Texts.SkipLink,
        SkipReason.OnlineOnly => Texts.SkipOnlineOnly,
        SkipReason.FileAndFolder => Texts.SkipFileAndFolder,
        SkipReason.CopyFailed => Texts.SkipCopyFailed,
        SkipReason.InUse => Texts.SkipInUse,
        SkipReason.NoRoom => Texts.SkipNoRoom,
        SkipReason.SameName => Texts.SkipSameName,
        SkipReason.ChangedSince => Texts.SkipChanged,
        SkipReason.RemoveFailed => Texts.SkipRemoveFailed,
        SkipReason.NameNotAllowed => Texts.Format(Texts.SkipName, BackupLine.NameFaultOf(skipped.Path)),
        SkipReason.SavesPower => Texts.SkipPower,
        SkipReason.TooLarge => Texts.SkipTooLarge,
        _ => throw new ArgumentOutOfRangeException(nameof(skipped)),
    };
}
