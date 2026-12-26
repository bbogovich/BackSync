namespace BackSync.Core;

internal enum DriveState
{
    /// <summary>Its marker cannot be read now, so nothing can be said about it.</summary>
    Unreadable,

    /// <summary>BitLocker has locked it, so its marker cannot be read either.</summary>
    Locked,

    /// <summary>It has nothing in common with a known drive.</summary>
    Unknown,

    /// <summary>The user has said that it is something else.</summary>
    LeftAlone,

    Recognised,

    /// <summary>Only the user can tell.</summary>
    Unsure,
}

/// <summary>What a connected partition is.</summary>
/// <param name="Drive">The drive it was recognised as.</param>
/// <param name="Question">Set when it is unsure. Twins share one.</param>
internal sealed record DriveMatch(
    Partition Partition, Guid? MarkerId, DriveState State, Drive? Drive = null, DriveQuestion? Question = null);

/// <summary>
/// Decides which connected partition is which known drive (R-PLC-002). Letter, name and size are not looked at (C7).
/// </summary>
internal static class DriveRecognition
{
    public static IReadOnlyList<DriveMatch> Recognise(
        IReadOnlyList<(Partition Partition, DriveMarkerLook Marker)> connected, IReadOnlyList<Drive> known,
        IReadOnlyList<DriveEvidence> leftAlone)
    {
        var matches = connected.Select(c => Certain(c.Partition, c.Marker)).ToList();
        var present = matches.Where(m => m?.Drive is not null).Select(m => m!.Drive!.Id).ToHashSet();
        return [.. matches.Select((m, i) => m ?? Uncertain(connected[i].Partition, connected[i].Marker.DriveId))];

        // Null when it is none of the clear cases.
        DriveMatch? Certain(Partition partition, DriveMarkerLook marker)
        {
            if (partition.IsLocked)
            {
                return new DriveMatch(partition, null, DriveState.Locked);
            }

            if (!marker.CanBeRead)
            {
                return new DriveMatch(partition, null, DriveState.Unreadable);
            }

            if (marker.DriveId is { } id)
            {
                if (known.FirstOrDefault(d => d.Id == id) is not { } marked)
                {
                    return null;
                }

                if (connected.Where(c => c.Marker.DriveId == id).Select(c => c.Partition).ToList() is { Count: > 1 } twins)
                {
                    var question = new DriveQuestion(DriveQuestionKind.Twins, marked, twins, id, false, false, false);
                    return new DriveMatch(partition, id, DriveState.Unsure, null, question);
                }

                return HasPartition(marked, partition) ? new DriveMatch(partition, id, DriveState.Recognised, marked) : null;
            }

            // Without a marker both numbers must point to one drive, and no other partition may be that drive.
            return known.Where(d => HasBoth(d, partition)).ToList() is [var drive]
                && !connected.Any(c => c.Marker.DriveId == drive.Id
                    || (c.Partition != partition && c.Marker.DriveId is null && HasBoth(drive, c.Partition)))
                    ? new DriveMatch(partition, null, DriveState.Recognised, drive)
                    : null;
        }

        DriveMatch Uncertain(Partition partition, Guid? marker)
        {
            // The drive that it agrees with most; of equals, one that is not connected itself.
            var candidate = known
                .Where(d => d.Id == marker || HasPartition(d, partition) || HasHardware(d, partition))
                .OrderByDescending(d => d.Id == marker)
                .ThenByDescending(d => HasPartition(d, partition))
                .ThenBy(d => present.Contains(d.Id))
                .FirstOrDefault();
            if (candidate is null)
            {
                return new DriveMatch(partition, marker, DriveState.Unknown);
            }

            var question = new DriveQuestion(
                DriveQuestionKind.Unsure, candidate, [partition], marker, HasPartition(candidate, partition),
                HasHardware(candidate, partition), present.Contains(candidate.Id));
            return leftAlone.Contains(question.Evidence)
                ? new DriveMatch(partition, marker, DriveState.LeftAlone)
                : new DriveMatch(partition, marker, DriveState.Unsure, null, question);
        }
    }

    private static bool HasBoth(Drive drive, Partition partition) =>
        HasPartition(drive, partition) && HasHardware(drive, partition);

    private static bool HasPartition(Drive drive, Partition partition) =>
        partition.Serial.Length > 0 && drive.PartitionSerial == partition.Serial;

    private static bool HasHardware(Drive drive, Partition partition) =>
        !string.IsNullOrEmpty(partition.HardwareSerial) && drive.HardwareSerial == partition.HardwareSerial;
}
