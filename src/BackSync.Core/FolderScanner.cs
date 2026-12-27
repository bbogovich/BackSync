namespace BackSync.Core;

/// <summary>Lists a place, folder by folder (A-SCAN-1).</summary>
/// <param name="rules">What the user leaves out now; the standard rules when there is nobody to ask.</param>
public sealed class FolderScanner(IFolderLister lister, Func<LeaveOutRules>? rules = null) : IScanner
{
    // FILE_ATTRIBUTE_OFFLINE, _RECALL_ON_OPEN and _RECALL_ON_DATA_ACCESS: reading the file would fetch its contents.
    internal const FileAttributes OnlineOnly = FileAttributes.Offline | (FileAttributes)0x40000 | (FileAttributes)0x400000;

    public FolderScanner()
        : this(new FolderLister())
    {
    }

    /// <inheritdoc/>
    public LeaveOutRules LeaveOut => rules?.Invoke() ?? LeaveOutRules.Standard;

    /// <inheritdoc/>
    public ScanResult Scan(string root, CancellationToken cancellationToken)
    {
        var leaveOut = LeaveOut;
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
                if (leaveOut.LeavesOutName(item.Name))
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
}
