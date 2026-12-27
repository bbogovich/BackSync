using System.Buffers;

namespace BackSync.Core;

/// <summary>The files that make up a BackSync, from the list that the build puts beside them.</summary>
/// <remarks>
/// Only what is on the list is copied by an installation and deleted by a removal, so that neither takes a file of the user.
/// A folder without the list, such as the output of a developer's build, cannot be installed.
/// </remarks>
public sealed record ProgramList(Version Version, IReadOnlyList<string> Files)
{
    public const string FileName = "BackSync.files.txt";
    public const string ProgramName = "BackSync.exe";

    private const string Head = "BackSync ";
    private static readonly SearchValues<char> Allowed =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789._-+/");

    /// <summary>Reads the list, or returns null when there is none that can be used.</summary>
    public static ProgramList? Read(string folder)
    {
        string[] lines;
        try
        {
            lines = File.ReadAllLines(Path.Combine(folder, FileName));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        if (lines is not [var head, ..] || !head.StartsWith(Head, StringComparison.Ordinal) || !Version.TryParse(head[Head.Length..], out var version))
        {
            return null;
        }

        string[] files = [.. lines.Skip(1).Where(l => l.Length > 0).Select(l => l.Replace('\\', '/')).Distinct(StringComparer.OrdinalIgnoreCase)];
        return files.All(IsInside) && files.Contains(ProgramName) ? new(version, files) : null;
    }

    /// <summary>All files, with the list itself as the last one: while it is there, what is beside it can be cleaned up.</summary>
    public IEnumerable<string> All => Files.Where(f => !f.Equals(FileName, StringComparison.OrdinalIgnoreCase)).Append(FileName);

    /// <summary>The folders in the program's folder, those within others first.</summary>
    public IEnumerable<string> Folders => Files
        .SelectMany(f => f.Split('/').SkipLast(1).Select((_, i) => string.Join('/', f.Split('/').Take(i + 1))))
        .Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(f => f.Count(c => c == '/'));

    /// <summary>
    /// What deletes the program once it has ended, because Windows deletes no program that runs. It names each file, takes
    /// only empty folders away, and finds the place in the variable, as a path may have signs that a script cannot hold.
    /// </summary>
    public string DeleteScript(string variable)
    {
        const string Sleep = "\"%SystemRoot%\\System32\\ping.exe\" -n 2 127.0.0.1 >nul";
        List<string> lines =
        [
            "@echo off",
            "for /l %%i in (1,1,60) do (",
            $"  del /f /q \"%{variable}%\\{ProgramName}\" 2>nul",
            $"  if not exist \"%{variable}%\\{ProgramName}\" goto ended",
            $"  {Sleep}",
            ")",
            "goto over",
            ":ended",
            Sleep,
            .. All.Select(f => $"del /f /q \"%{variable}%\\{f.Replace('/', '\\')}\" 2>nul"),
            .. Folders.Select(f => $"rd \"%{variable}%\\{f.Replace('/', '\\')}\" 2>nul"),
            $"rd \"%{variable}%\" 2>nul",
            ":over",
            "del /q \"%~f0\"",
        ];
        return string.Join("\r\n", lines) + "\r\n";
    }

    private static bool IsInside(string file) =>
        !file.AsSpan().ContainsAnyExcept(Allowed) && file.Split('/').All(part => part.Trim('.').Length > 0);
}
