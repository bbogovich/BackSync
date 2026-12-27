using BackSync.Core;

namespace BackSync.Store;

/// <content>The checks of drives (R-HLT-003).</content>
public sealed partial class SqliteStore : ICheckStore
{
    public IReadOnlyList<DriveCheck> GetChecks() =>
        Read(
            """
            SELECT target, started, part, path, files, bytes, unjudged, total_files, total_bytes, reminded,
                last_started, last_ended, last_files, last_bytes, last_damaged, last_unjudged
            FROM drive_check
            """,
            r => new DriveCheck(r.GetGuid(0))
            {
                StartedUtc = Time(r, 1), Part = r.GetString(2), Path = r.GetString(3), Files = r.GetInt32(4),
                Bytes = r.GetInt64(5), Unjudged = r.GetInt32(6), TotalFiles = r.GetInt32(7), TotalBytes = r.GetInt64(8),
                RemindedUtc = Time(r, 9),
                Last = Time(r, 10) is { } started
                    ? new CheckDone(started, Time(r, 11)!.Value, r.GetInt32(12), r.GetInt64(13), r.GetInt32(14), r.GetInt32(15))
                    : null,
            });

    public void SaveCheck(DriveCheck check, IReadOnlyList<DamagedCopy> found, IReadOnlyList<FoundHash> hashes) =>
        Write(run =>
        {
            run(
                """
                INSERT INTO drive_check
                    (target, started, part, path, files, bytes, unjudged, total_files, total_bytes,
                    last_started, last_ended, last_files, last_bytes, last_damaged, last_unjudged)
                VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15)
                ON CONFLICT (target) DO UPDATE SET
                    started = excluded.started, part = excluded.part, path = excluded.path, files = excluded.files,
                    bytes = excluded.bytes, unjudged = excluded.unjudged, total_files = excluded.total_files,
                    total_bytes = excluded.total_bytes, last_started = excluded.last_started, last_ended = excluded.last_ended,
                    last_files = excluded.last_files, last_bytes = excluded.last_bytes, last_damaged = excluded.last_damaged,
                    last_unjudged = excluded.last_unjudged
                """,
                [
                    check.Target, check.StartedUtc, check.Part, check.Path, check.Files, check.Bytes, check.Unjudged,
                    check.TotalFiles, check.TotalBytes, check.Last?.StartedUtc, check.Last?.EndedUtc, check.Last?.Files,
                    check.Last?.Bytes, check.Last?.Damaged, check.Last?.Unjudged,
                ]);
            if (check is { StartedUtc: not null, Part: "" })
            {
                run("DELETE FROM drive_damage WHERE target = $1", [check.Target]);
                run("DELETE FROM drive_check WHERE target NOT IN (SELECT id FROM drive UNION SELECT id FROM place)", []);
            }

            foreach (var d in found)
            {
                run(
                    """
                    INSERT OR REPLACE INTO drive_damage (target, part, path_key, path, task, taken, folder, reason)
                    VALUES ($1, $2, $3, $4, $5, $6, $7, $8)
                    """,
                    [check.Target, d.Part, PathNames.Key(d.Path), d.Path, d.Task, d.TakenUtc, d.Folder, d.Reason]);
            }

            foreach (var (link, known, hash) in hashes)
            {
                run(
                    """
                    UPDATE baseline SET hash = $1
                    WHERE link_id = $2 AND path_key = $3 AND hash IS NULL
                        AND size_a = $4 AND time_a = $5 AND size_b = $6 AND time_b = $7
                    """,
                    [hash, link, PathNames.Key(known.Path), known.SizeA, known.TimeAUtc, known.SizeB, known.TimeBUtc]);
            }
        });

    public void SaveCheckReminder(Guid target, DateTime remindedUtc) =>
        Write(run => run(
            "INSERT INTO drive_check (target, reminded) VALUES ($1, $2) ON CONFLICT (target) DO UPDATE SET reminded = excluded.reminded",
            [target, remindedUtc]));

    public IReadOnlyList<DamagedCopy> GetDamaged(Guid target) =>
        Read(
            "SELECT part, task, taken, folder, path, reason FROM drive_damage WHERE target = $1 ORDER BY taken, task, path_key",
            r => new DamagedCopy(r.GetGuid(0), r.GetString(1), Time(r, 2), r.GetString(3), r.GetString(4), Name<DamageReason>(r, 5)),
            target);

    public void RemoveDamaged(Guid target, DamagedCopy copy) =>
        Write(run => run(
            "DELETE FROM drive_damage WHERE target = $1 AND part = $2 AND path_key = $3", [target, copy.Part, PathNames.Key(copy.Path)]));
}
