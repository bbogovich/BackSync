namespace BackSync.Core;

/// <summary>Every change to a file of a place, and every change to a folder but making it, goes through here, so that tests can let any of them fail.</summary>
internal class DestinationFiles
{
    /// <summary>Opens a new file for writing, in place of one with this name.</summary>
    public virtual FileStream Create(string path) => new(path, FileMode.Create, FileAccess.Write, FileShare.None, 1);

    public virtual void SetModified(string path, DateTime modifiedUtc) => File.SetLastWriteTimeUtc(path, modifiedUtc);

    public virtual void MarkReadOnly(string path) => File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);

    public virtual void SetFolderModified(string path, DateTime modifiedUtc) => Directory.SetLastWriteTimeUtc(path, modifiedUtc);

    public virtual void Move(string from, string to, bool overwrite)
    {
        if (overwrite)
        {
            AllowChange(to);
        }

        File.Move(from, to, overwrite);
    }

    public virtual void Delete(string path)
    {
        AllowChange(path);
        File.Delete(path);
    }

    /// <summary>Deletes a folder that is empty.</summary>
    public virtual void DeleteFolder(string path)
    {
        AllowChange(path);
        Directory.Delete(path);
    }

    /// <summary>Windows neither replaces nor deletes a file or folder that is marked as read-only.</summary>
    private static void AllowChange(string path)
    {
        if (Path.Exists(path) && File.GetAttributes(path) is var attributes && attributes.HasFlag(FileAttributes.ReadOnly))
        {
            File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        }
    }
}
