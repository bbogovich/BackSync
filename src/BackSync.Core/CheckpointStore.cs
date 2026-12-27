using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BackSync.Core;

/// <summary>
/// The checkpoints of a place (ADR-5): <c>BackSync Checkpoints/&lt;task name&gt;/&lt;yyyy-MM-dd HHmm&gt;/</c>, each with
/// its list beside the folder, <c>&lt;yyyy-MM-dd HHmm&gt;.jsonl</c>. The first line of the list says whose the checkpoint
/// is and whether it is finished; each further line is a file, or a path that was skipped.
/// </summary>
/// <remarks>
/// A list is only replaced as a whole, and it is there before the first file is copied. So whatever has no list, or one
/// that cannot be read, is not known to be BackSync's own, and is neither shown nor deleted.
/// </remarks>
public sealed class CheckpointStore : ICheckpoints
{
    internal const string HomeName = "BackSync Checkpoints";
    private const string ListSuffix = ".jsonl";
    private const int LongestName = 100;

    private static readonly JsonSerializerOptions Json = new()
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly DestinationFiles _files;

    public CheckpointStore()
        : this(new DestinationFiles())
    {
    }

    internal CheckpointStore(DestinationFiles files) => _files = files;

    public IReadOnlyList<Checkpoint> List(string root, Guid taskId) => ListOf(root, taskId);

    /// <summary>The finished checkpoints of all tasks, also of those of another computer, newest first (R-RST-002.C5).</summary>
    internal static IReadOnlyList<Checkpoint> ListAll(string root) => ListOf(root, null);

    /// <summary>The folder with the files of the checkpoint; null when it is not there any more.</summary>
    internal static string? FolderOf(string root, Checkpoint checkpoint) =>
        FileOf(root, checkpoint) is { } file && Directory.Exists(FolderOf(file)) ? FolderOf(file) : null;

    private static IReadOnlyList<Checkpoint> ListOf(string root, Guid? taskId) =>
    [
        .. ListsOf(root, taskId)
            .Where(l => l.Head.IsFinished && Directory.Exists(FolderOf(l.File)))
            .Select(l => new Checkpoint(
                l.Head.Id, l.Head.TaskId, l.Head.TaskName ?? "", l.Head.TakenUtc,
                Path.GetRelativePath(root, FolderOf(l.File)).Replace(Path.DirectorySeparatorChar, '/'),
                l.Head.FileCount, l.Head.TotalSize, l.Head.SkippedCount))
            .OrderByDescending(c => c.TakenUtc).ThenByDescending(c => c.Folder, StringComparer.Ordinal),
    ];

    public CheckpointContents? Read(string root, Checkpoint checkpoint) =>
        FileOf(root, checkpoint) is { } file && ReadLines(file) is { } lines
            ? new CheckpointContents(
                [.. lines.Where(l => l.Hash is not null).Select(l => new CheckpointFile(l.Path, l.Size ?? 0, l.ModifiedUtc ?? default, l.Hash!))],
                [.. lines.Where(l => l.Skipped is not null).Select(l => new SkippedPath(l.Path, l.Skipped!.Value))])
            : null;

    public string? FolderWith(string root, Checkpoint checkpoint, string path) =>
        FileOf(root, checkpoint) is { } file && Locate(FolderOf(file), path, []) is { } full && File.Exists(full) ? FolderOf(file) : null;

    public ICheckpointDraft Begin(string root, Guid taskId, string taskName, DateTimeOffset taken, IReadOnlyList<string> files)
    {
        if (!Directory.Exists(root))
        {
            throw new DirectoryNotFoundException(root); // it must not be made anew where a drive has gone away
        }

        var above = Path.Combine(root, HomeName, FolderNameOf(taskName));
        Directory.CreateDirectory(above);
        if (!IsWithoutLinks(root, above, []))
        {
            throw new IOException("The folder for checkpoints is a link to another folder.");
        }

        var head = new Head(Guid.NewGuid(), taskId, taskName, taken.UtcDateTime, false, 0, 0, 0);
        var name = taken.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture);
        for (var count = 1; ; count++)
        {
            var folder = Path.Combine(above, count == 1 ? name : string.Create(CultureInfo.InvariantCulture, $"{name} ({count})"));
            if (Path.Exists(folder) || File.Exists(folder + ListSuffix))
            {
                continue;
            }

            try
            {
                Write(folder + ListSuffix, head, files.Select(f => new Line(f)), overwrite: false);
            }
            catch (IOException) when (File.Exists(folder + ListSuffix))
            {
                continue; // another computer was faster
            }

            Directory.CreateDirectory(folder);
            return new Draft(this, root, folder, head);
        }
    }

    public CheckpointRemoval Delete(string root, Checkpoint checkpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            if (FileOf(root, checkpoint) is not { } file || ReadHead(file) is not { } head || ReadLines(file) is not { } lines)
            {
                return CheckpointRemoval.Unfinished;
            }

            // First of all: from now on it lacks files, whatever happens.
            Write(file, head with { IsFinished = false }, lines, overwrite: true);
            return Erase(root, file, lines, cancellationToken);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            return CheckpointRemoval.Unfinished;
        }
    }

    public bool HasUnfinished(string root, Guid taskId) =>
        ListsOf(root, taskId).Any(l => !l.Head.IsFinished) || PartsOf(root, taskId).Any();

    public void RemoveUnfinished(string root, Guid taskId, CancellationToken cancellationToken)
    {
        foreach (var (file, _) in ListsOf(root, taskId).Where(l => !l.Head.IsFinished).ToList())
        {
            if (ReadLines(file) is { } lines)
            {
                Erase(root, file, lines, cancellationToken);
            }
        }

        // A list that was cut off while it was written has a name of its own.
        foreach (var part in PartsOf(root, taskId))
        {
            Quietly(() => _files.Delete(part));
        }
    }

    /// <summary>The task's name as Windows allows it for a folder.</summary>
    private static string FolderNameOf(string taskName)
    {
        var name = WindowsNames.Clean(taskName);
        name = name[..Math.Min(name.Length, LongestName)].Trim().TrimEnd('.', ' ');
        return name.Length == 0 || WindowsNames.Find(name) is not null ? "_" + name : name;
    }

    private static string FolderOf(string file) => file[..^ListSuffix.Length];

    private static string PartSuffixOf(Guid taskId) => $".{taskId:N}{FileMover.PartSuffix}";

    private static string[] TaskFolders(string root)
    {
        var home = Path.Combine(root, HomeName);
        return !Directory.Exists(home) || !IsWithoutLinks(root, home, [])
            ? []
            : Directory.GetDirectories(home, "*", new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint });
    }

    private static IEnumerable<string> PartsOf(string root, Guid taskId) =>
        TaskFolders(root).SelectMany(f => Directory.GetFiles(f, "*" + PartSuffixOf(taskId)));

    private static IEnumerable<(string File, Head Head)> ListsOf(string root, Guid? taskId)
    {
        foreach (var file in TaskFolders(root).SelectMany(f => Directory.GetFiles(f, "*" + ListSuffix)))
        {
            if (ReadHead(file) is { } head && (taskId is null || head.TaskId == taskId))
            {
                yield return (file, head);
            }
        }
    }

    /// <summary>The list of this very checkpoint; null when it is not there any more.</summary>
    private static string? FileOf(string root, Checkpoint checkpoint) =>
        ListsOf(root, checkpoint.TaskId).Where(l => l.Head.Id == checkpoint.Id).Select(l => l.File).FirstOrDefault();

    private static Head? ReadHead(string file)
    {
        try
        {
            return Parse<Head>(File.ReadLines(file).FirstOrDefault()) is { } head && head.Id != Guid.Empty ? head : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>All lines after the first; null when any of them cannot be read.</summary>
    private static List<Line>? ReadLines(string file)
    {
        try
        {
            var lines = new List<Line>();
            foreach (var text in File.ReadLines(file).Skip(1))
            {
                if (Parse<Line>(text) is not { Path: not null } line)
                {
                    return null;
                }

                lines.Add(line);
            }

            return lines;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static T? Parse<T>(string? text)
        where T : class
    {
        try
        {
            return string.IsNullOrEmpty(text) ? null : JsonSerializer.Deserialize<T>(text, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private void Write(string file, Head head, IEnumerable<Line> lines, bool overwrite)
    {
        var part = FolderOf(file) + PartSuffixOf(head.TaskId);
        try
        {
            using (var stream = _files.Create(part))
            {
                // It is unbuffered, and a list can have a line for each of a million files.
                using var buffered = new BufferedStream(stream, 1 << 16);
                using var writer = new StreamWriter(buffered);
                writer.WriteLine(JsonSerializer.Serialize(head, Json));
                foreach (var line in lines)
                {
                    writer.WriteLine(JsonSerializer.Serialize(line, Json));
                }

                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            _files.Move(part, file, overwrite);
        }
        catch
        {
            Quietly(() => _files.Delete(part));
            throw;
        }
    }

    /// <summary>
    /// Deletes the files that the list names, then the folders that are empty, and the list last. What the list does not
    /// name is not BackSync's, and stays.
    /// </summary>
    private CheckpointRemoval Erase(string root, string file, IReadOnlyList<Line> lines, CancellationToken cancellationToken)
    {
        var folder = FolderOf(file);
        var isWhole = true;
        if (Directory.Exists(folder) && IsWithoutLinks(root, folder, []))
        {
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var path in lines.Where(l => l.Skipped is null).Select(l => l.Path))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Locate(folder, path, known) is not { } full)
                {
                    continue;
                }

                isWhole &= Try(() => _files.Delete(full)) && Try(() => _files.Delete(full + FileMover.PartSuffix));
            }

            var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var empty in Directory.GetDirectories(folder, "*", options).Append(folder).OrderByDescending(f => f.Length))
            {
                if (!Directory.EnumerateFileSystemEntries(empty).Any())
                {
                    isWhole &= Try(() => _files.DeleteFolder(empty));
                }
            }
        }

        // Asked of the place: a drive that has just gone away must not look like one without files.
        if (!isWhole || !Directory.Exists(root) || !Try(() => _files.Delete(file)))
        {
            return CheckpointRemoval.Unfinished;
        }

        return Directory.Exists(folder) ? CheckpointRemoval.OthersLeft : CheckpointRemoval.Gone;
    }

    /// <summary>
    /// The full path of a file of the checkpoint, or null when its folder is not there. The list is on a drive that
    /// others can write to, so a path that leads out of the folder is none.
    /// </summary>
    internal static string? Locate(string folder, string path, HashSet<string> known)
    {
        var full = Path.GetFullPath(Paths.Full(folder, path));
        return full.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            && Directory.Exists(Path.GetDirectoryName(full))
            && IsWithoutLinks(folder, Path.GetDirectoryName(full)!, known)
            && !(File.Exists(full) && File.GetAttributes(full).HasFlag(FileAttributes.ReparsePoint))
                ? full
                : null;
    }

    /// <summary>Whether no folder from <paramref name="root"/> down to this one is a link to another.</summary>
    /// <param name="known">Folders that were looked at before.</param>
    private static bool IsWithoutLinks(string root, string folder, HashSet<string> known)
    {
        for (var at = folder; at.Length > root.TrimEnd(Path.DirectorySeparatorChar).Length + 1 && !known.Contains(at); at = Path.GetDirectoryName(at)!)
        {
            if (File.GetAttributes(at).HasFlag(FileAttributes.ReparsePoint))
            {
                return false;
            }
        }

        known.Add(folder);
        return true;
    }

    private static bool Try(Action change)
    {
        try
        {
            change();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void Quietly(Action change) => Try(change);

    private sealed class Draft(CheckpointStore store, string root, string folder, Head head) : ICheckpointDraft
    {
        public string Root => folder;

        // Some network drives keep no attributes; the checkpoint does its work without them.
        public void Protect(string path) => Quietly(() => store._files.MarkReadOnly(Paths.Full(folder, path)));

        public void Finish(CheckpointContents contents) => store.Write(
            folder + ListSuffix,
            head with
            {
                IsFinished = true,
                FileCount = contents.Files.Count,
                TotalSize = contents.Files.Sum(f => f.Size),
                SkippedCount = contents.Skipped.Count,
            },
            contents.Files.Select(f => new Line(f.Path, f.Size, f.ModifiedUtc, f.Hash))
                .Concat(contents.Skipped.Select(s => new Line(s.Path, Skipped: s.Reason))),
            overwrite: true);

        public void Discard()
        {
            if (ReadLines(folder + ListSuffix) is { } lines)
            {
                store.Erase(root, folder + ListSuffix, lines, CancellationToken.None);
            }
        }
    }

    /// <summary>The first line of a list.</summary>
    /// <param name="TaskId">Whose it is: on a network drive, another computer may be writing to the same folder.</param>
    private sealed record Head(
        Guid Id, Guid TaskId, string? TaskName, DateTime TakenUtc, bool IsFinished, int FileCount, long TotalSize, int SkippedCount);

    /// <summary>A file, with its fingerprint once it is copied, or a path that was skipped, with the reason.</summary>
    private sealed record Line(
        string Path, long? Size = null, DateTime? ModifiedUtc = null, string? Hash = null, SkipReason? Skipped = null);
}
