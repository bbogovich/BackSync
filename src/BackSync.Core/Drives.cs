namespace BackSync.Core;

/// <summary>A part of an external drive that has a letter now, as Windows describes it (A-WIN-1.P1).</summary>
/// <param name="Root">The path of its root, such as "E:\".</param>
/// <param name="Serial">The number it got when it was formatted.</param>
/// <param name="HardwareSerial">The number of the device; null when its USB case reports none.</param>
/// <param name="Size">In bytes.</param>
public sealed record Partition(
    string Root, string Name, string Serial, string? HardwareSerial, string? Model, string Format, long Size)
{
    /// <summary>
    /// BitLocker has locked it (R-PLC-003.C5). Only its root and what the device says of itself are known then.
    /// </summary>
    public bool IsLocked { get; init; }

    /// <summary>The path of the folder below the root, or null when the folder is not on this partition.</summary>
    internal string? PathBelow(string folder) => Below(Root, folder);

    internal static string? Below(string root, string folder)
    {
        root = Trim(root);
        folder = Trim(folder);
        return !folder.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? null
            : folder.Length == root.Length ? ""
            : folder[root.Length] is '\\' or '/' ? folder[(root.Length + 1)..]
            : null;
    }

    private static string Trim(string path) => path.TrimEnd('\\', '/');
}

/// <summary>Lists what is connected (A-WIN-1.K1).</summary>
public interface IPartitions
{
    /// <summary>The partitions of external drives that have a letter and can be read now, or are locked.</summary>
    /// <param name="except">Roots of which nothing is asked, because even that would open the drive.</param>
    IReadOnlyList<Partition> GetExternal(IReadOnlyCollection<string> except);

    /// <summary>
    /// What stands behind each letter of a disk now, in a form that is only good for comparing. No disk is asked for
    /// it, so that one that sleeps goes on sleeping. Each starts with the root, and is another one when the drive has
    /// been connected again.
    /// </summary>
    IReadOnlyList<string> GetMounted();
}

/// <summary>A drive that BackSync knows (M-DRV-1).</summary>
/// <param name="Name">What the user calls it.</param>
/// <param name="LastLetter">Where it was seen last. It is shown at most, and never used to recognise the drive.</param>
public sealed record Drive(
    Guid Id, string Name, string PartitionName, string PartitionSerial, string? HardwareSerial, string? Model,
    string Format, long Size, bool OffSite = false, string? LastLetter = null);

/// <summary>
/// What a connected drive looked like when the user said that it is not the known drive. When any of it is different,
/// BackSync asks again.
/// </summary>
public sealed record DriveEvidence(Guid DriveId, Guid? MarkerId, string PartitionSerial, string? HardwareSerial);

/// <summary>Why BackSync asks about a drive.</summary>
public enum DriveQuestionKind
{
    /// <summary>One drive agrees with a known one only in part (kind unsureDrive).</summary>
    Unsure,

    /// <summary>Several connected drives carry the marker of the same known drive.</summary>
    Twins,
}

/// <summary>What the user says about a drive (UC-2).</summary>
public enum DriveAnswer
{
    SomethingElse,
    Known,
    Replacement,
}

/// <summary>
/// A question about connected drives. It is worked out from what is connected, so it is open for as long as the
/// reason for it is there.
/// </summary>
/// <param name="Drive">The known drive that it could be.</param>
/// <param name="Partitions">The partition in question; for twins, all that carry the marker.</param>
/// <param name="MarkerId">The driveId in its marker, which may be one that is not known.</param>
/// <param name="IsElsewhere">The known drive itself is connected too, so this one cannot be it.</param>
public sealed record DriveQuestion(
    DriveQuestionKind Kind, Drive Drive, IReadOnlyList<Partition> Partitions, Guid? MarkerId,
    bool PartitionMatches, bool HardwareMatches, bool IsElsewhere)
{
    public bool MarkerMatches => MarkerId == Drive.Id;

    /// <summary>The same for the same question, whatever the letters are.</summary>
    public string Key => string.Join(
        '|', Partitions.Select(p => $"{p.Serial}/{p.HardwareSerial}").Order(StringComparer.Ordinal)
            .Prepend($"{Kind}/{Drive.Id}/{MarkerId}/{IsElsewhere}"));

    internal DriveEvidence Evidence => new(Drive.Id, MarkerId, Partitions[0].Serial, Partitions[0].HardwareSerial);
}
