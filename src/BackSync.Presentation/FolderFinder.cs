using BackSync.Core;

namespace BackSync.Presentation;

/// <summary>Finds out whether a chosen folder can be used, and how to tell the user. Not for the thread of the user interface.</summary>
internal static class FolderFinder
{
    /// <summary>Checks a destination. A whole drive is not used: then it is the folder of BackSync's own on it.</summary>
    public static (ChosenFolder Folder, FolderRefusal? Refusal) Check(ChosenFolder folder, Func<ChosenFolder, FolderRefusal?> check)
    {
        var refusal = Guard(() => check(folder));
        if (refusal is not { Reason: PlaceRefusal.WholeDrive, Suggestion: { } instead })
        {
            return (folder, refusal);
        }

        var own = folder with { Path = instead, IsNew = true };
        return (own, Guard(() => check(own)));
    }

    /// <summary>What was found out about a folder that was checked.</summary>
    /// <param name="named">The name that the user gave to a drive meanwhile, or null.</param>
    public static SetupFinding Find(TaskSetup setup, ChosenFolder folder, FolderRefusal? refusal, Func<Partition, NewDrive?> named)
    {
        if (refusal is not null)
        {
            return new(folder, Error: TextOf(refusal, folder.Path));
        }

        var partition = setup.NewDriveOf(folder.Path);
        var drive = partition is null ? null : named(partition);
        folder = folder with { Drive = drive };
        return partition is not null && drive is null
            ? new(folder, Unnamed: partition, Error: Texts.SetupDriveProblem.With(folder.Path))
            : new(folder, setup.NameOf(folder), drive?.OffSite ?? setup.IsOffSite(folder.Path));
    }

    /// <summary>What cannot even be looked at cannot be used.</summary>
    public static FolderRefusal? Guard(Func<FolderRefusal?> check)
    {
        try
        {
            return check();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return new FolderRefusal(PlaceRefusal.CannotOpen);
        }
    }

    public static string TextOf(FolderRefusal refusal, string folder) => (refusal.Reason switch
    {
        PlaceRefusal.CannotWrite => Texts.RefusedCannotWriteProblem,
        PlaceRefusal.KnownElsewhere => Texts.RefusedKnownElsewhereProblem,
        PlaceRefusal.DriveUnsure => Texts.RefusedDriveUnsureProblem,
        PlaceRefusal.AlreadyUsed => Texts.RefusedAlreadyUsedProblem,
        PlaceRefusal.Overlaps => Texts.RefusedOverlapsProblem,
        PlaceRefusal.UsedByTask => Texts.RefusedUsedByTaskProblem,
        PlaceRefusal.Circle => Texts.RefusedCircleProblem,
        PlaceRefusal.WholeDrive => Texts.RefusedWholeDriveProblem,
        _ => Texts.RefusedCannotOpenProblem,
    }).With(folder, refusal.Task ?? "");

    public static string TooLarge(string place, FileEntry file) => Texts.SetupTooLargeProblem.With(place, file.Path, SizeText.Of(file.Size));
}
