using BackSync.Core;

namespace BackSync.Store;

/// <summary>What BackSync keeps for itself on this computer, as a whole.</summary>
public static class StoreData
{
    private static readonly string[] Beside = ["", "-wal", "-shm", "-journal"]; // what SQLite puts beside a database

    /// <summary>Deletes settings, history and notes, and the folder if nothing else is in it (R-RUN-004.C7).</summary>
    /// <remarks>Only names that BackSync gives are deleted. It throws when one of them is still there afterwards.</remarks>
    public static void Delete(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        string[] databases = [Path.Combine(folder, "backsync.db"), .. Directory.GetFiles(folder, "backsync-damaged-????????-??????.db")];
        foreach (var file in databases.SelectMany(d => Beside.Select(b => d + b)))
        {
            File.Delete(file);
        }

        var opened = Path.Combine(folder, "Opened");
        WaitingFiles.DeleteCopies(opened);
        var log = new LogFile(folder, TimeProvider.System).Location;
        File.Delete(log);
        File.Delete(log + ".old");
        DeleteIfEmpty(opened);
        DeleteIfEmpty(Path.GetDirectoryName(log)!);
        DeleteIfEmpty(folder);
    }

    private static void DeleteIfEmpty(string folder)
    {
        if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
        {
            Directory.Delete(folder);
        }
    }
}
