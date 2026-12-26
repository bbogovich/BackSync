using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace BackSync.Store;

/// <summary>Notes for finding out what went wrong, beside the database (R-DAT-001.C1). It never fails.</summary>
/// <remarks>It holds no names of files, folders or people: the message of an error can contain them, so it is left out.</remarks>
public sealed class LogFile(string folder, TimeProvider time)
{
    private const long LongestFile = 1024 * 1024;

    private readonly Lock _lock = new();

    public string Location { get; } = Path.Combine(folder, "logs", "backsync.log");

    /// <summary>Adds what was going on, and of the error its kind, its numbers and where in the code it arose.</summary>
    public void Write(string message, Exception? error) =>
        Write(error is null ? message : $"{message} {string.Join("\n  because of ", Causes(error).Select(Describe))}");

    /// <summary>Adds a line. When the file is full it becomes the old one, and the one before that is deleted.</summary>
    public void Write(string message)
    {
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Location)!);
                if (new FileInfo(Location) is { Exists: true, Length: > LongestFile })
                {
                    File.Move(Location, Location + ".old", true);
                }

                File.AppendAllText(
                    Location,
                    string.Create(CultureInfo.InvariantCulture, $"{time.GetLocalNow():yyyy-MM-dd HH:mm:ss zzz} {message}\n"));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Losing a note must not stop a backup.
        }
    }

    private static IEnumerable<Exception> Causes(Exception error) =>
        (error is AggregateException several ? several.InnerExceptions : error.InnerException is { } one ? [one] : [])
            .SelectMany(Causes).Prepend(error);

    private static string Describe(Exception error)
    {
        var number = error switch
        {
            SqliteException e => $" SQLite {e.SqliteExtendedErrorCode}",
            Win32Exception e => $" Windows {e.NativeErrorCode}",
            _ => "",
        };
        var places = new StackTrace(error, false).GetFrames().Select(f => f.GetMethod()).OfType<System.Reflection.MethodBase>()
            .Select(m => $"\n    at {m.DeclaringType?.FullName}.{m.Name}");
        return $"{error.GetType().FullName} 0x{error.HResult:X8}{number}{string.Concat(places)}";
    }
}
