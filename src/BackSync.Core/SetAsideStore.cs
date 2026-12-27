using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BackSync.Core;

/// <summary>For whom and since when files are set aside, and for how many days; 0 means that they are not.</summary>
public sealed record SetAsideRule(Guid TaskId, string TaskName, DateTime RunUtc, int KeepDays)
{
    private const int LeastDays = 30;

    /// <summary>Why files are set aside that a new version replaces.</summary>
    internal SetAsideReason WhenReplaced { get; private init; } = SetAsideReason.Replaced;

    /// <summary>The rule for the first match of a two-way sync, whose answer is about many files at once (R-SYN-002.V1).</summary>
    internal SetAsideRule ForFirstMatch() => AtLeastThirtyDays() with { WhenReplaced = SetAsideReason.Matched };

    /// <summary>The rule for what makes way for a file that the user puts back (R-RST-002.C2).</summary>
    internal SetAsideRule ForPuttingBack() => AtLeastThirtyDays() with { WhenReplaced = SetAsideReason.BroughtBack };

    /// <summary>
    /// Whether <see cref="KeepDays"/> stay as they are for the files set aside by this rule; otherwise the days that
    /// their task has later replace them (R-CPY-002.C3).
    /// </summary>
    internal bool HasOwnDays { get; private init; }

    /// <summary>For how many days a file is kept that stays 30 days at least, in a task that keeps files this long.</summary>
    public static int AtLeastThirty(int keepDays) => Math.Max(LeastDays, keepDays);

    /// <summary>The rule for files that stay this long, even if the task keeps nothing, now or later.</summary>
    internal SetAsideRule AtLeastThirtyDays() => this with { KeepDays = AtLeastThirty(KeepDays), HasOwnDays = true };
}

/// <summary>Why a file was set aside.</summary>
public enum SetAsideReason
{
    Replaced,
    Removed,

    /// <summary>An older file was brought back in its place.</summary>
    BroughtBack,

    /// <summary>It was replaced in the first match of a two-way sync.</summary>
    Matched,
}

/// <summary>A file that was set aside.</summary>
/// <param name="Folder">The folder of its run, below <c>.backsync/removed</c>.</param>
/// <param name="Path">Its path in the place, before and after it is brought back.</param>
public sealed record SetAsideFile(
    string Folder, string Path, DateTime TimeUtc, Guid TaskId, string TaskName, SetAsideReason Reason, int KeepDays, long Size)
{
    /// <summary>
    /// Whether <see cref="KeepDays"/> count for it whatever its task keeps now. Null when its line does not say so,
    /// because an earlier version wrote it.
    /// </summary>
    internal bool? HasOwnDays { get; init; }
}

/// <summary>
/// The files a place no longer shows but still has (R-CPY-002): <c>.backsync/removed/&lt;run&gt;/&lt;path&gt;</c>, with
/// one line for each in <c>&lt;run&gt;.jsonl</c> beside the folder. A line is written before its file is moved, and
/// never changed: a line without a file means nothing.
/// </summary>
public sealed class SetAsideStore
{
    private const string RecordsSuffix = ".jsonl";

    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };

    private readonly DestinationFiles _files;
    private readonly Lock _lock = new();

    internal SetAsideStore(DestinationFiles files) => _files = files;

    /// <summary>The files set aside in the place, oldest first.</summary>
    public IReadOnlyList<SetAsideFile> List(string root)
    {
        lock (_lock)
        {
            var removed = RemovedIn(root);
            if (!Directory.Exists(removed))
            {
                return [];
            }

            var found = new List<SetAsideFile>();
            foreach (var records in Directory.GetFiles(removed, "*" + RecordsSuffix))
            {
                found.AddRange(Read(root, records));
            }

            return [.. found.OrderBy(f => f.TimeUtc).ThenBy(f => f.Folder, StringComparer.Ordinal).ThenBy(f => f.Path, StringComparer.Ordinal)];
        }
    }

    /// <summary>Puts the file back at its path. A file that is there now is set aside, whatever the rule says.</summary>
    /// <returns>The run folder of the file that was there; null when there was none.</returns>
    public string? BringBack(string root, SetAsideFile file, SetAsideRule rule)
    {
        lock (_lock)
        {
            if (Locate(root, file.Folder, file.Path) is not { } kept)
            {
                throw new FileNotFoundException("The file is no longer set aside.", file.Path);
            }

            var target = Paths.Full(root, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            var present = File.Exists(target)
                ? Keep(root, file.Path, rule.AtLeastThirtyDays(), SetAsideReason.BroughtBack)
                : null;
            try
            {
                _files.Move(kept, target, false);
            }
            catch when (present is not null)
            {
                PutBack(root, file.Path, present);
                throw;
            }

            Tidy(root, file.Folder);
            return present is null ? null : RunFolderOf(root, present);
        }
    }

    /// <summary>
    /// Deletes the files that are older than their task keeps them now. When the task is gone or keeps nothing now, and
    /// for a file with days of its own, the days that counted when it was set aside do. When it is not known whether
    /// it has, the longer time counts. A file that cannot be deleted is left for the next time.
    /// </summary>
    /// <param name="cancellationToken">Stops it before the next file; the rest is still set aside then.</param>
    public void Expire(string root, DateTime nowUtc, Func<Guid, int?> keepDaysOfTask, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            Delete(root, List(root).Where(file =>
                nowUtc - file.TimeUtc > TimeSpan.FromDays(DaysOf(file, keepDaysOfTask(file.TaskId)))), cancellationToken);

            // What a run that was cut off may have left behind.
            if (Directory.Exists(RemovedIn(root)))
            {
                foreach (var records in Directory.GetFiles(RemovedIn(root), "*" + RecordsSuffix))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Tidy(root, Path.GetFileNameWithoutExtension(records));
                }
            }
        }
    }

    /// <summary>For how many days the file is kept, when its task keeps files this long now; null when the task is gone.</summary>
    internal static int DaysOf(SetAsideFile file, int? keepDaysNow) => (file.HasOwnDays, keepDaysNow) switch
    {
        (false, > 0 and var now) => now,
        (null, > 0 and var now) => Math.Max(now, file.KeepDays),
        _ => file.KeepDays,
    };

    /// <summary>The folder that holds what was set aside in one run.</summary>
    internal static string FolderOf(string root, string runFolder) => Path.Combine(RemovedIn(root), runFolder);

    /// <summary>The name of the run folder that a file set aside is in.</summary>
    internal static string RunFolderOf(string root, string kept) =>
        Path.GetRelativePath(RemovedIn(root), kept).Split(Path.DirectorySeparatorChar)[0];

    /// <summary>Deletes files for good before their time. Only the user can decide that.</summary>
    /// <param name="cancellationToken">Stops it before the next file; the rest is still set aside then.</param>
    public void Delete(string root, IEnumerable<SetAsideFile> files, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Locate(root, file.Folder, file.Path) is { } kept)
                {
                    Quietly(() => _files.Delete(kept));
                    folders.Add(file.Folder);
                }
            }

            foreach (var folder in folders)
            {
                Tidy(root, folder);
            }
        }
    }

    /// <summary>Moves a file of the place to the files set aside. Returns where it is now.</summary>
    internal string Keep(string root, string path, SetAsideRule rule, SetAsideReason reason)
    {
        lock (_lock)
        {
            var source = Paths.Full(root, path);
            var removed = RemovedIn(root);
            Paths.CreateOwnFolder(root);
            var stamp = rule.RunUtc.ToString("yyyy-MM-dd HH-mm-ss'Z'", CultureInfo.InvariantCulture);
            var folder = stamp;
            for (var n = 2; !IsFree(Path.Combine(removed, folder), path); n++)
            {
                folder = $"{stamp}-{n}";
            }

            var kept = Paths.Full(Path.Combine(removed, folder), path);
            Directory.CreateDirectory(Path.GetDirectoryName(kept)!);
            var record = new Record(path, rule.RunUtc, rule.TaskId, rule.TaskName, reason, rule.KeepDays, rule.HasOwnDays);
            using (var records = new FileStream(
                Path.Combine(removed, folder + RecordsSuffix), FileMode.Append, FileAccess.Write, FileShare.Read))
            {
                // The first line break ends a line that a power cut may have torn.
                records.Write([(byte)'\n', .. JsonSerializer.SerializeToUtf8Bytes(record, Json), (byte)'\n']);
                records.Flush(flushToDisk: true);
            }

            try
            {
                _files.Move(source, kept, false);
            }
            catch
            {
                Tidy(root, folder); // a file that is in use is tried again and again
                throw;
            }

            return kept;
        }
    }

    /// <summary>Undoes <see cref="Keep"/> when what was to come in place of the file did not.</summary>
    internal void PutBack(string root, string path, string kept)
    {
        lock (_lock)
        {
            Quietly(() => _files.Move(kept, Paths.Full(root, path), false));
            Tidy(root, RunFolderOf(root, kept));
        }
    }

    private static string RemovedIn(string root) => Path.Combine(PlaceMarker.FolderIn(root), "removed");

    /// <summary>Whether nothing has the path yet, nor a file the name of one of its folders.</summary>
    private static bool IsFree(string folder, string path)
    {
        for (var end = path.Length; end > 0; end = path.LastIndexOf('/', end - 1))
        {
            var full = Paths.Full(folder, path[..end]);
            if (File.Exists(full) || (end == path.Length && Directory.Exists(full)))
            {
                return false;
            }
        }

        return true;
    }

    private static List<SetAsideFile> Read(string root, string records)
    {
        var folder = Path.GetFileNameWithoutExtension(records);
        var last = new Dictionary<string, SetAsideFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadLines(records))
        {
            Record? record;
            try
            {
                record = line.Length == 0 ? null : JsonSerializer.Deserialize<Record>(line, Json);
            }
            catch (JsonException)
            {
                continue; // torn by a power cut, before its file was moved
            }

            // Without its time, nobody can tell when a file is due: it is left where it is.
            if (record is { Path: { } path, TimeUtc: { } time } && Locate(root, folder, path) is { } kept)
            {
                last[path] = new SetAsideFile(
                    folder, path, time, record.TaskId, record.TaskName ?? "", record.Reason,
                    record.KeepDays > 0 ? record.KeepDays : SetAsideRule.AtLeastThirty(0), new FileInfo(kept).Length)
                {
                    HasOwnDays = record.HasOwnDays
                        ?? (record.Reason is SetAsideReason.BroughtBack or SetAsideReason.Matched ? true : null),
                };
            }
        }

        return [.. last.Values];
    }

    /// <summary>
    /// The full path of a file set aside, or null when there is none. The records are on a drive that others can
    /// write to, so a path that leads out of the folder or of the place, or to BackSync's own files, is none.
    /// </summary>
    internal static string? Locate(string root, string folder, string path)
    {
        var home = Path.GetFullPath(Path.Combine(RemovedIn(root), folder));
        var kept = Path.GetFullPath(Paths.Full(home, path));
        if (Path.GetDirectoryName(home) != Path.GetFullPath(RemovedIn(root))
            || !kept.StartsWith(home + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || PlaceMarker.IsFolder(Path.GetRelativePath(home, kept).Split(Path.DirectorySeparatorChar)[0])
            || !File.Exists(kept))
        {
            return null;
        }

        for (var at = kept; at.Length > home.Length; at = Path.GetDirectoryName(at)!)
        {
            if (File.GetAttributes(at).HasFlag(FileAttributes.ReparsePoint))
            {
                return null;
            }
        }

        return kept;
    }

    /// <summary>Deletes the folders of a run that are empty, and its records once nothing is left of it.</summary>
    private static void Tidy(string root, string folder)
    {
        var removed = RemovedIn(root);
        var home = Path.Combine(removed, folder);
        Quietly(() =>
        {
            var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var empty in Directory.GetDirectories(home, "*", options).Append(home).OrderByDescending(f => f.Length))
            {
                if (!Directory.EnumerateFileSystemEntries(empty).Any())
                {
                    Directory.Delete(empty);
                }
            }

            // Asked of the folder above: a drive that has just gone away must not look like one without files.
            if (Directory.GetDirectories(removed, folder).Length == 0)
            {
                File.Delete(home + RecordsSuffix);
            }
        });
    }

    private static void Quietly(Action change)
    {
        try
        {
            change();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // What stays is still set aside, and is looked at again the next day.
        }
    }

    private sealed record Record(
        string? Path, DateTime? TimeUtc, Guid TaskId, string? TaskName, SetAsideReason Reason, int KeepDays, bool? HasOwnDays);
}
