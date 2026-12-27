using System.IO.Enumeration;

namespace BackSync.Core;

/// <summary>Lists a place, folder by folder (A-SCAN-1).</summary>
public sealed class FolderScanner(IFolderLister lister) : IScanner
{
    // FILE_ATTRIBUTE_OFFLINE, _RECALL_ON_OPEN and _RECALL_ON_DATA_ACCESS: reading the file would fetch its contents.
    internal const FileAttributes OnlineOnly = FileAttributes.Offline | (FileAttributes)0x40000 | (FileAttributes)0x400000;

    // BackSync's own folders and files, and what programs, Windows and Mac make for themselves (R-SCN-001.C3).
    // The marker is among them: a copied one would make two folders look like one place.
    private static readonly string[] LeftOutNames =
    [
        PlaceMarker.FolderName, Marker.Drive.FolderName, "BackSync Checkpoints", "*" + FileMover.PartSuffix,
        "~$*", "*.tmp", "Thumbs.db", "desktop.ini", ".DS_Store", "._*", "$RECYCLE.BIN", "System Volume Information",
    ];

    public FolderScanner()
        : this(new FolderLister())
    {
    }

    /// <summary>Whether a scan leaves the path out, for its own name or that of a folder above it.</summary>
    internal static bool IsLeftOut(string path) => path.Split('/').Any(IsNameLeftOut);

    /// <inheritdoc/>
    public ScanResult Scan(string root, CancellationToken cancellationToken)
    {
        var entries = new List<FileEntry>();
        var skipped = new List<SkippedPath>();
        var leftovers = new List<string>();
        var leftOut = new List<string>();
        var folders = new Stack<(string Folder, string Path)>();
        folders.Push((root, ""));

        while (folders.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();
            IReadOnlyList<FolderItem> items;
            try
            {
                items = lister.List(next.Folder);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (next.Path.Length == 0)
                {
                    return ScanResult.Absent;
                }

                skipped.Add(new SkippedPath(next.Path, SkipReason.Unreadable));
                continue;
            }

            foreach (var item in items)
            {
                var path = next.Path.Length == 0 ? item.Name : next.Path + "/" + item.Name;
                var isFolder = item.Attributes.HasFlag(FileAttributes.Directory);
                if (IsNameLeftOut(item.Name))
                {
                    if (!isFolder && !item.IsLink && item.Name.EndsWith(FileMover.PartSuffix, StringComparison.OrdinalIgnoreCase))
                    {
                        leftovers.Add(path);
                    }
                    else
                    {
                        leftOut.Add(path);
                    }

                    continue;
                }

                if (item.IsLink)
                {
                    skipped.Add(new SkippedPath(path, SkipReason.Link));
                    continue;
                }

                if (!isFolder && (item.Attributes & OnlineOnly) != 0)
                {
                    skipped.Add(new SkippedPath(path, SkipReason.OnlineOnly));
                    continue;
                }

                entries.Add(new FileEntry(path, isFolder, item.Size, item.ModifiedUtc, item.Attributes));
                if (isFolder)
                {
                    folders.Push((Path.Combine(next.Folder, item.Name), path));
                }
            }
        }

        return new ScanResult(true, entries, skipped) { Leftovers = leftovers, LeftOut = leftOut };
    }

    /// <inheritdoc/>
    public FileEntry? Find(string root, string path)
    {
        var full = Paths.Full(root, path);
        try
        {
            var attributes = File.GetAttributes(full);
            if (attributes.HasFlag(FileAttributes.Directory))
            {
                return new FileEntry(path, true, 0, default, attributes);
            }

            var file = new FileInfo(full);
            return new FileEntry(path, false, file.Length, file.LastWriteTimeUtc, attributes);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public bool IsPresent(string root) => Directory.Exists(root);

    private static bool IsNameLeftOut(string name) =>
        LeftOutNames.Any(pattern => FileSystemName.MatchesSimpleExpression(pattern, name));
}
