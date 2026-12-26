using System.Globalization;

namespace BackSync.Store;

/// <summary>Notes for finding out what went wrong, beside the database (R-DAT-001.C1). It never fails.</summary>
public sealed class LogFile(string folder, TimeProvider time)
{
    private const long LongestFile = 1024 * 1024;

    private readonly Lock _lock = new();
    private readonly string _path = Path.Combine(folder, "logs", "backsync.log");

    /// <summary>Adds a line. When the file is full it becomes the old one, and the one before that is deleted.</summary>
    public void Write(string message)
    {
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                if (new FileInfo(_path) is { Exists: true, Length: > LongestFile })
                {
                    File.Move(_path, _path + ".old", true);
                }

                File.AppendAllText(
                    _path,
                    string.Create(CultureInfo.InvariantCulture, $"{time.GetLocalNow():yyyy-MM-dd HH:mm:ss zzz} {message}\n"));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Losing a note must not stop a backup.
        }
    }
}
