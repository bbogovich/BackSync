using System.Text;

namespace BackSync.Core;

/// <summary>A copy of the settings as it is on a drive.</summary>
/// <param name="ComputerId">The computer in the name of the file.</param>
/// <param name="Text">Null when it cannot be read, or is larger than any copy.</param>
public sealed record SettingsFile(Guid ComputerId, string? Text);

/// <summary>The copies of the settings on a drive: one file for each computer, so that none writes over that of another.</summary>
public interface ISettingsFiles
{
    /// <summary>All copies on the drive with this root.</summary>
    /// <exception cref="IOException">The drive cannot be read.</exception>
    IReadOnlyList<SettingsFile> Read(string root);

    /// <summary>Writes the copy of one computer. The one before is there until the new one is whole.</summary>
    /// <exception cref="IOException">It cannot be written; the one before is as it was.</exception>
    void Write(string root, Guid computerId, string text);
}

/// <summary>The copies in the hidden folder <c>.backsync-drive</c> at the root of a drive.</summary>
public sealed class SettingsFiles : ISettingsFiles
{
    private const string Prefix = "settings-";
    private const string Suffix = ".json";

    // Nobody has more computers. It keeps a drive that somebody has filled with them from being read for ever.
    private const int Most = 100;

    /// <inheritdoc/>
    public IReadOnlyList<SettingsFile> Read(string root)
    {
        var folder = new DirectoryInfo(Marker.Drive.FolderIn(root));
        if (!folder.Exists || IsLink(folder))
        {
            return [];
        }

        return [.. folder.EnumerateFiles(Prefix + "*" + Suffix).Where(f => !IsLink(f))
            .Select(f => (File: f, Id: IdOf(f.Name))).Where(f => f.Id is not null)
            .OrderByDescending(f => f.File.LastWriteTimeUtc).Take(Most)
            .Select(f => new SettingsFile(f.Id!.Value, TextOf(f.File)))];
    }

    /// <inheritdoc/>
    public void Write(string root, Guid computerId, string text)
    {
        var folder = new DirectoryInfo(Marker.Drive.FolderIn(root));
        if (folder.Exists && IsLink(folder))
        {
            throw new IOException("The folder for the settings leads somewhere else.");
        }

        WholeFile.Write(folder.FullName, Prefix + computerId.ToString("D") + Suffix, text);
    }

    private static Guid? IdOf(string name) =>
        Guid.TryParseExact(name[Prefix.Length..^Suffix.Length], "D", out var id) && id != Guid.Empty ? id : null;

    private static bool IsLink(FileSystemInfo info) => info.Attributes.HasFlag(FileAttributes.ReparsePoint);

    private static string? TextOf(FileInfo file)
    {
        try
        {
            using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            if (stream.Length > CopiedSettings.Largest)
            {
                return null;
            }

            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

/// <summary>Writes a small file in a hidden folder as a whole or not at all.</summary>
internal static class WholeFile
{
    public static void Write(string folder, string name, string text)
    {
        var isNew = !Directory.Exists(folder);
        var target = Path.Combine(folder, name);
        var part = target + FileMover.PartSuffix;
        try
        {
            Paths.CreateHidden(folder);
            using (var file = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(Encoding.UTF8.GetBytes(text));
                file.Flush(flushToDisk: true);
            }

            File.Move(part, target, overwrite: true);
        }
        catch
        {
            FileMover.Quietly(() => File.Delete(part));
            if (isNew)
            {
                FileMover.Quietly(() => Directory.Delete(folder)); // only when it is empty
            }

            throw;
        }
    }
}
