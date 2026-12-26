namespace BackSync.Core;

/// <summary>Lists a folder of the file system.</summary>
public sealed class FolderScanner : IScanner
{
    // Nothing is left out silently: hidden files are listed and an unreadable folder raises an error.
    private static readonly EnumerationOptions Everything = new() { AttributesToSkip = 0, IgnoreInaccessible = false };

    /// <inheritdoc/>
    public ScanResult Scan(string root, CancellationToken cancellationToken)
    {
        var entries = new List<FileEntry>();
        var skipped = new List<SkippedPath>();
        var folders = new Stack<(DirectoryInfo Folder, string Path)>();
        folders.Push((new DirectoryInfo(root), ""));

        while (folders.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();
            FileSystemInfo[] children;
            try
            {
                children = next.Folder.GetFileSystemInfos("*", Everything);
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

            foreach (var child in children)
            {
                var path = next.Path.Length == 0 ? child.Name : next.Path + "/" + child.Name;
                if (child.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    skipped.Add(new SkippedPath(path, SkipReason.Link));
                }
                else if (child is DirectoryInfo folder)
                {
                    entries.Add(new FileEntry(path, true, 0, folder.LastWriteTimeUtc));
                    folders.Push((folder, path));
                }
                else
                {
                    entries.Add(new FileEntry(path, false, ((FileInfo)child).Length, child.LastWriteTimeUtc));
                }
            }
        }

        return new ScanResult(true, entries, skipped);
    }
}
