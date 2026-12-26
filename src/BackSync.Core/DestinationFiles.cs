namespace BackSync.Core;

/// <summary>Every change to a file of a place goes through here, so that tests can let any of them fail.</summary>
internal class DestinationFiles
{
    /// <summary>Opens a new file for writing, in place of one with this name.</summary>
    public virtual FileStream Create(string path) => new(path, FileMode.Create, FileAccess.Write, FileShare.None, 1);

    public virtual void SetModified(string path, DateTime modifiedUtc) => File.SetLastWriteTimeUtc(path, modifiedUtc);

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

    /// <summary>Windows neither replaces nor deletes a file that is marked as read-only.</summary>
    private static void AllowChange(string path)
    {
        if (File.Exists(path) && File.GetAttributes(path) is var attributes && attributes.HasFlag(FileAttributes.ReadOnly))
        {
            File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        }
    }
}
