using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>A file that the last run left as it was, with the reason and what to do in words (SCR-TASK-01.E5).</summary>
public sealed record SkippedFile
{
    /// <param name="isTriedAgain">Whether files in use are tried again by themselves.</param>
    public SkippedFile(SkippedPath skipped, bool isTriedAgain)
    {
        Path = skipped.Path;
        (Why, WhatToDo) = skipped.Reason switch
        {
            SkipReason.Unreadable => (Texts.SkipUnreadable, Texts.SkipUnreadableDo),
            SkipReason.Link => (Texts.SkipLink, Texts.SkipLinkDo),
            SkipReason.OnlineOnly => (Texts.SkipOnlineOnly, Texts.SkipOnlineOnlyDo),
            SkipReason.FileAndFolder => (Texts.SkipFileAndFolder, Texts.SkipFileAndFolderDo),
            SkipReason.CopyFailed => (Texts.SkipCopyFailed, Texts.SkipCopyFailedDo),
            SkipReason.InUse => (Texts.SkipInUse, isTriedAgain ? Texts.SkipInUseAgain : Texts.SkipInUseDo),
            SkipReason.NoRoom => (Texts.SkipNoRoom, Texts.SkipNoRoomDo),
            SkipReason.SameName => (Texts.SkipSameName, Texts.SkipSameNameDo),
            SkipReason.ChangedSince => (Texts.SkipChanged, Texts.SkipChangedDo),
            SkipReason.RemoveFailed => (Texts.SkipRemoveFailed, Texts.SkipRemoveFailedDo),
            SkipReason.NameNotAllowed => (Texts.Format(Texts.SkipName, BackupLine.NameFaultOf(skipped.Path)), Texts.SkipNameDo),
            SkipReason.SavesPower => (Texts.SkipPower, Texts.SkipPowerDo),
            SkipReason.TooLarge => (Texts.SkipTooLarge, Texts.SkipTooLargeDo),
            _ => throw new ArgumentOutOfRangeException(nameof(skipped)),
        };
    }

    public string Path { get; }

    public string Why { get; }

    public string WhatToDo { get; }

    /// <summary>The row as one sentence, for screen readers.</summary>
    public string Announcement => $"{Path}. {Why} {WhatToDo}";
}
