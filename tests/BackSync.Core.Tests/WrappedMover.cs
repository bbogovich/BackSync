namespace BackSync.Core.Tests;

/// <summary>The real file mover, for tests that change a part of it.</summary>
internal class WrappedMover : IFileMover
{
    private readonly FileMover _mover = new();

    public void CreateFolder(string root, string path) => _mover.CreateFolder(root, path);

    public virtual CopiedFile CopyFile(
        string fromRoot, string toRoot, string path, SetAsideRule? replace, CancellationToken cancellationToken,
        string? target = null, Action<long>? copied = null) =>
        _mover.CopyFile(fromRoot, toRoot, path, replace, cancellationToken, target, copied);

    public void RemoveFile(string root, string path, SetAsideRule rule) => _mover.RemoveFile(root, path, rule);

    public void RemoveFolder(string root, string path) => _mover.RemoveFolder(root, path);

    public DateTime SetModified(string root, string path, bool isFolder, DateTime modifiedUtc) =>
        _mover.SetModified(root, path, isFolder, modifiedUtc);

    public virtual string Hash(string root, string path, CancellationToken cancellationToken) => _mover.Hash(root, path, cancellationToken);

    public void DeleteLeftover(string root, string path) => _mover.DeleteLeftover(root, path);

    public bool CanWrite(string root) => _mover.CanWrite(root);

    public void WriteMarker(string root, Guid placeId) => _mover.WriteMarker(root, placeId);

    public void WriteDriveMarker(string root, Guid driveId) => _mover.WriteDriveMarker(root, driveId);

    public void RemoveMarker(string root, Guid placeId) => _mover.RemoveMarker(root, placeId);
}
