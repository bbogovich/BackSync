namespace BackSync.Core.Tests;

/// <summary>The marker of a place (R-PLC-001) in real folders.</summary>
public sealed class MarkerTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("backsync-marker-").FullName;
    private readonly FileMover _mover = new();
    private readonly PlaceFolders _folders = new();

    public void Dispose() => Directory.Delete(_root, true);

    private string Marker => Path.Combine(_root, ".backsync", "place.json");

    /// <summary>R-PLC-001.TC-1 (C2): the marker holds the placeId, in a hidden folder.</summary>
    [Fact]
    public void TheMarkerIsWrittenInAHiddenFolderAndReadBack()
    {
        var id = Guid.NewGuid();

        _mover.WriteMarker(_root, id);

        Assert.Contains(id.ToString(), File.ReadAllText(Marker), StringComparison.Ordinal);
        Assert.True(File.GetAttributes(Path.GetDirectoryName(Marker)!).HasFlag(FileAttributes.Hidden));
        Assert.Equal([Marker], Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
        Assert.Equal(new FolderLook(true, true, id), _folders.Look(_root));

        var other = Guid.NewGuid();
        _mover.WriteMarker(_root, other);
        Assert.Equal(other, _folders.Look(_root).MarkerId);
    }

    /// <summary>R-PLC-002.TC-3 (C1): the marker of a drive, in a real folder. It does not count as contents.</summary>
    [Fact]
    public void TheMarkerOfADriveIsWrittenAndReadBack()
    {
        Assert.Equal(new DriveMarkerLook(true, null), _folders.LookAtDrive(_root));
        var id = Guid.NewGuid();

        _mover.WriteDriveMarker(_root, id);

        var file = Path.Combine(_root, ".backsync-drive", "drive.json");
        Assert.Equal([file], Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
        Assert.Equal($$"""{"driveId":"{{id}}"}""", File.ReadAllText(file));
        Assert.True(File.GetAttributes(Path.GetDirectoryName(file)!).HasFlag(FileAttributes.Hidden));
        Assert.Equal(new DriveMarkerLook(true, id), _folders.LookAtDrive(_root));
        Assert.Equal(new FolderLook(true, true), _folders.Look(_root));

        using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.False(_folders.LookAtDrive(_root).CanBeRead);
        }

        File.WriteAllText(file, "{");
        Assert.Equal(new DriveMarkerLook(true, null), _folders.LookAtDrive(_root));
        Assert.False(_folders.LookAtDrive(Path.Combine(_root, "nothing")).CanBeRead);
    }

    /// <summary>R-UI-001.C6: only the marker of this place is taken away, and nothing else that lies beside it.</summary>
    [Fact]
    public void AMarkerIsRemovedOnlyForItsOwnPlace()
    {
        var id = Guid.NewGuid();
        _mover.WriteMarker(_root, id);

        _mover.RemoveMarker(_root, Guid.NewGuid());
        Assert.True(File.Exists(Marker));

        var other = Path.Combine(Path.GetDirectoryName(Marker)!, "kept");
        File.WriteAllText(other, "a");
        _mover.RemoveMarker(_root, id);
        Assert.Equal([other], Directory.GetFiles(_root, "*", SearchOption.AllDirectories));

        File.Delete(other);
        _mover.WriteMarker(_root, id);
        _mover.RemoveMarker(_root, id);
        _mover.RemoveMarker(_root, id);
        Assert.Empty(Directory.GetFileSystemEntries(_root));
    }

    [Fact]
    public void AFolderWithAFileIsNotEmpty()
    {
        Assert.Equal(new FolderLook(true, true), _folders.Look(_root));
        File.WriteAllText(Path.Combine(_root, "a"), "a");
        Assert.Equal(new FolderLook(true, false), _folders.Look(_root));
    }

    [Fact]
    public void AMissingFolderCannotBeRead() =>
        Assert.False(_folders.Look(Path.Combine(_root, "nothing")).CanBeRead);

    /// <summary>R-PLC-001.TC-4, third part (C8).</summary>
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"placeId\":7}")]
    [InlineData("{\"placeId\":\"x\"}")]
    public void ADamagedMarkerIsNoMarker(string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Marker)!);
        File.WriteAllText(Marker, contents);

        Assert.Equal(new FolderLook(true, true), _folders.Look(_root));
    }

    /// <summary>
    /// R-PLC-001.TC-4, last part (C8). Otherwise a moment without access would look like a folder that was never
    /// marked, and it would be marked anew.
    /// </summary>
    [Fact]
    public void AMarkerInUseIsNotAMissingMarker()
    {
        _mover.WriteMarker(_root, Guid.NewGuid());
        using var other = new FileStream(Marker, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.False(_folders.Look(_root).CanBeRead);
    }

    /// <summary>R-PLC-001.TC-3 (C5): a folder that cannot be written to is found out, and nothing is left in it.</summary>
    [Fact]
    public void TryingToWriteLeavesNothingBehind()
    {
        Assert.True(_mover.CanWrite(_root));
        Assert.Empty(Directory.GetFileSystemEntries(_root));
        Assert.False(_mover.CanWrite(Path.Combine(_root, "nothing")));

        if (!OperatingSystem.IsWindows())
        {
            var mode = File.GetUnixFileMode(_root);
            File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            Assert.False(_mover.CanWrite(_root));
            Assert.Throws<UnauthorizedAccessException>(() => _mover.WriteMarker(_root, Guid.NewGuid()));
            Assert.Empty(Directory.GetFileSystemEntries(_root));
            File.SetUnixFileMode(_root, mode);
        }
    }
}
