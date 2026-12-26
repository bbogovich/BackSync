namespace BackSync.Core;

/// <summary>One file or folder as its folder lists it.</summary>
/// <param name="IsLink">Whether it stands for another file or folder.</param>
public sealed record FolderItem(string Name, FileAttributes Attributes, long Size, DateTime ModifiedUtc, bool IsLink);

/// <summary>Lists one folder, not those in it, without opening files (A-WIN-1.P3).</summary>
public interface IFolderLister
{
    /// <summary>
    /// Everything the folder holds. It throws an <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>
    /// when the list would not be complete.
    /// </summary>
    IReadOnlyList<FolderItem> List(string folder);
}

/// <summary>Lists a folder of any file system.</summary>
public class FolderLister : IFolderLister
{
    // Nothing is left out silently: hidden files are listed and an unreadable folder raises an error.
    internal static readonly EnumerationOptions Everything = new() { AttributesToSkip = 0, IgnoreInaccessible = false };

    /// <inheritdoc/>
    public IReadOnlyList<FolderItem> List(string folder) =>
        [.. new DirectoryInfo(folder).EnumerateFileSystemInfos("*", Everything).Select(i => new FolderItem(
            i.Name, i.Attributes, i is FileInfo file ? file.Length : 0, i.LastWriteTimeUtc,
            i.Attributes.HasFlag(FileAttributes.ReparsePoint) && IsLink(i.FullName)))];

    /// <summary>Whether a reparse point is a link. Only Windows has others, so without asking it every one counts as a link.</summary>
    protected virtual bool IsLink(string reparsePoint) => true;
}
