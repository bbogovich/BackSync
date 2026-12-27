using BackSync.Core;
using Microsoft.Data.Sqlite;

namespace BackSync.Store;

/// <content>The history (R-HLT-002).</content>
public sealed partial class SqliteStore
{
    // So many files are read for a search before a run that is going on gets its turn.
    private const int Chunk = 20_000;

    private const string EntryColumns =
        """
        id, kind, started, ended, task_id, link_id, task_name, from_name, to_name, purpose, outcome,
        copied, replaced, removed, skipped, asked, to_first, missing, path, answer, since
        """;

    // The entries to which a file in history_left belongs.
    private const string Leaving =
        "h.id BETWEEN l.first AND l.last AND (l.owner = '' OR (h.kind = 'Run' AND h.link_id = l.owner))";

    // The entries of what is going on. Any other without an end was cut off.
    private readonly HashSet<long> _active = [];

    public long AddHistory(HistoryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        lock (_lock)
        {
            var id = NewId();
            Write(run =>
            {
                AddEntry(run, id, entry);
                if (entry is { Kind: not HistoryKind.Run, LinkId: { } link })
                {
                    // After an answer, or after files were put back, the same files waiting again is news.
                    run(
                        """
                        UPDATE history SET over = 1
                        WHERE id = (SELECT max(id) FROM history WHERE link_id = $1 AND kind = 'Run' AND ended IS NOT NULL)
                        """,
                        [link]);
                }
            });
            if (entry.EndedUtc is null)
            {
                _active.Add(id);
            }

            return id;
        }
    }

    public void AddNote(HistoryNote note) => Write(run => Add(run, note));

    public void EndHistory(long entryId, HistoryEnd result)
    {
        ArgumentNullException.ThrowIfNull(result);
        lock (_lock)
        {
            _active.Remove(entryId);
            if (Entry(entryId) is not { } entry)
            {
                return;
            }

            var before = entry.Kind == HistoryKind.Run ? Before(entry) : null;
            var known = before is { IsOver: false } ? LeftUntil(entry.LinkId, before.Id) : [];
            var left = result.Left.ToHashSet();
            if (entry is { Kind: HistoryKind.Run, Purpose: not TaskPurpose.Checkpoint }
                && result.Copied + result.Replaced + result.Removed == 0
                && Read("SELECT 1 FROM history_item WHERE history_id = $1 LIMIT 1", r => r.GetInt32(0), entryId).Count == 0)
            {
                var isEmpty = result.Outcome == RunOutcome.Complete
                    || (result.Outcome == RunOutcome.CompleteWithSkips && left.Count == 0);
                if (isEmpty || (result.Outcome is RunOutcome.CompleteWithSkips or RunOutcome.Held
                    && result.Outcome == before?.Outcome && left.SetEquals(known)))
                {
                    Write(run =>
                    {
                        run("DELETE FROM history WHERE id = $1", [entryId]);
                        if (isEmpty && before is not null)
                        {
                            run("UPDATE history SET over = 1 WHERE id = $1", [before.Id]);
                        }
                    });
                    return;
                }
            }

            Write(run =>
            {
                run(
                    """
                    UPDATE history SET ended = $2, outcome = $3, copied = $4, replaced = $5, removed = $6, skipped = $7,
                        asked = $8, to_first = $9, missing = $10 WHERE id = $1
                    """,
                    [
                        entryId, result.EndedUtc, result.Outcome, result.Copied, result.Replaced, result.Removed,
                        left.Count(f => f.Act == FileAct.Skipped), result.Asked, result.ToFirst, result.MissingBytes,
                    ]);
                var owner = entry.Kind == HistoryKind.Run && entry.LinkId is { } link ? Id(link) : "";
                foreach (var file in left.Where(known.Contains))
                {
                    run(
                        "UPDATE history_left SET last = $5 WHERE owner = $1 AND path = $2 AND act = $3 AND reason = $4 AND last = $6",
                        [owner, file.Path, file.Act, file.Reason ?? "", entryId, before!.Id]);
                }

                foreach (var file in left.Where(f => !known.Contains(f)))
                {
                    run(
                        "INSERT INTO history_left (owner, path, act, reason, first, last) VALUES ($1, $2, $3, $4, $5, $5)",
                        [owner, file.Path, file.Act, file.Reason ?? "", entryId]);
                }
            });
        }
    }

    public void CutHistory(long entryId)
    {
        lock (_lock)
        {
            _active.Remove(entryId);
            Settle();
        }
    }

    public void RemoveHistory(long entryId)
    {
        lock (_lock)
        {
            Write(run => run("DELETE FROM history WHERE id = $1", [entryId]));
            _active.Remove(entryId);
        }
    }

    public IReadOnlyList<HistoryEntry> GetHistory() =>
        Read($"SELECT {EntryColumns} FROM history WHERE ended IS NOT NULL ORDER BY id DESC", ReadEntry);

    public IReadOnlyList<HistoryItem> GetHistoryFiles(long entryId)
    {
        lock (_lock)
        {
            return
            [
                .. Read("SELECT path, act, side, reason FROM history_item WHERE history_id = $1 ORDER BY number", ReadItem, entryId),
                .. Read(
                    $"""
                    SELECT l.path, l.act, NULL, l.reason FROM history h JOIN history_left l ON {Leaving}
                    WHERE h.id = $1 ORDER BY l.act DESC, l.path
                    """,
                    ReadItem, entryId),
            ];
        }
    }

    public IReadOnlyList<FoundInHistory> FindInHistory(string text, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        var part = PathNames.Key(text.Trim().Replace('\\', '/'));
        bool IsFound(string path) => PathNames.Key(path).Contains(part, StringComparison.Ordinal);
        cancellationToken.ThrowIfCancellationRequested();

        var entries = GetHistory().ToDictionary(e => e.Id);
        var found = new List<(long Entry, int Number, FoundInHistory File)>();
        foreach (var entry in entries.Values.Where(e => e.Path is { } path && IsFound(path)))
        {
            found.Add((entry.Id, 0, new(entry, new(entry.Path!, FileAct.Asked), entry.StartedUtc)));
        }

        // What was left run after run is found once, where it began.
        foreach (var (id, file) in Read(
            "SELECT path, act, NULL, reason, first FROM history_left",
            r => IsFound(r.GetString(0)) ? (Entry: r.GetInt64(4), File: ReadItem(r)) : default))
        {
            if (file is not null && entries.TryGetValue(id, out var entry))
            {
                found.Add((id, int.MaxValue, new(entry, file, entry.EndedUtc!.Value)));
            }
        }

        var others = found.Count;
        var (next, number) = (long.MaxValue, int.MaxValue);
        for (var isMore = true; isMore && found.Count - others < limit;)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var rows = Read(
                $"""
                SELECT path, act, side, reason, history_id, number, seconds FROM history_item
                WHERE (history_id, number) < ($1, $2) ORDER BY history_id DESC, number DESC LIMIT {Chunk}
                """,
                r => (Entry: r.GetInt64(4), Number: r.GetInt32(5), Seconds: r.GetInt32(6),
                    File: IsFound(r.GetString(0)) ? ReadItem(r) : null),
                next, number);
            foreach (var row in rows)
            {
                if (row.File is not null && entries.TryGetValue(row.Entry, out var entry))
                {
                    found.Add((row.Entry, row.Number, new(entry, row.File, entry.StartedUtc.AddSeconds(row.Seconds))));
                }
            }

            isMore = rows.Count == Chunk;
            if (isMore)
            {
                (next, number) = (rows[^1].Entry, rows[^1].Number);
            }
        }

        return [.. found.OrderByDescending(f => f.Entry).ThenByDescending(f => f.Number).Take(limit).Select(f => f.File)];
    }

    public void NotePresence(string key, string name, bool isDrive, bool isPresent, DateTime? seenUtc, DateTime nowUtc)
    {
        lock (_lock)
        {
            DateTime? since = Read("SELECT since FROM history_away WHERE name_key = $1", r => Time(r, 0), PathNames.Key(key))
                .SingleOrDefault();
            if (isPresent == since is null)
            {
                return;
            }

            var id = NewId();
            Write(run =>
            {
                if (isPresent)
                {
                    run("DELETE FROM history_away WHERE name_key = $1", [PathNames.Key(key)]);
                    AddEntry(run, id, new(id, isDrive ? HistoryKind.DriveBack : HistoryKind.PlaceBack, nowUtc)
                    {
                        EndedUtc = nowUtc, To = name, SinceUtc = since,
                    });
                }
                else
                {
                    var left = seenUtc is { } seen && seen < nowUtc ? seen : nowUtc;
                    run("INSERT INTO history_away (name_key, since) VALUES ($1, $2)", [PathNames.Key(key), left]);
                    AddEntry(run, id, new(id, isDrive ? HistoryKind.DriveLeft : HistoryKind.PlaceLeft, nowUtc)
                    {
                        EndedUtc = nowUtc, To = name,
                    });
                }
            });
        }
    }

    public void DeleteHistory(DateTime beforeUtc)
    {
        lock (_lock)
        {
            Settle();
            Write(run =>
            {
                run("DELETE FROM history WHERE started < $1 AND ended IS NOT NULL", [beforeUtc]);
                run($"DELETE FROM history_left AS l WHERE NOT EXISTS (SELECT 1 FROM history h WHERE {Leaving})", []);
                run(
                    $"""
                    UPDATE history_left AS l SET first = (SELECT min(h.id) FROM history h WHERE {Leaving})
                    WHERE first NOT IN (SELECT id FROM history)
                    """,
                    []);

                // The status, the reminders and the next checkpoint follow from these two rows of a link (R-HLT-001.C1).
                run(
                    """
                    DELETE FROM run WHERE started < $1
                        AND rowid NOT IN (SELECT max(rowid) FROM run GROUP BY link_id)
                        AND rowid NOT IN (
                            SELECT max(rowid) FROM run WHERE outcome IN ('Complete', 'CompleteWithSkips') GROUP BY link_id)
                    """,
                    [beforeUtc]);
            });
        }
    }

    // A history that cannot be put in order keeps nobody from the tasks. It is tried again each hour.
    private void SettleAtStart()
    {
        try
        {
            if (Read("SELECT 1 FROM sqlite_master WHERE name = 'history'", r => r.GetInt32(0)).Count > 0)
            {
                Settle();
            }
        }
        catch (SqliteException)
        {
        }
    }

    /// <summary>Ends the entries that were cut off, with what their notes say (M-RUN-1.I1).</summary>
    private void Settle()
    {
        foreach (var id in Read("SELECT id FROM history WHERE ended IS NULL", r => r.GetInt64(0)).Where(id => !_active.Contains(id)))
        {
            Write(run => run(
                """
                UPDATE history SET outcome = 'Stopped', ended = started + $2 * n.seconds, copied = n.copied,
                    replaced = n.replaced, removed = n.removed, asked = n.asked, to_first = n.to_first
                FROM (
                    SELECT coalesce(max(seconds), 0) AS seconds,
                        count(*) FILTER (WHERE act = 'Copied') AS copied, count(*) FILTER (WHERE act = 'Replaced') AS replaced,
                        count(*) FILTER (WHERE act = 'Removed') AS removed, count(*) FILTER (WHERE act = 'Asked') AS asked,
                        count(*) FILTER (WHERE act IN ('Copied', 'Replaced') AND side = 'A') AS to_first
                    FROM history_item WHERE history_id = $1) AS n
                WHERE id = $1
                """,
                [id, TimeSpan.TicksPerSecond]));
        }
    }

    private HistoryEntry? Entry(long id) =>
        Read($"SELECT {EntryColumns} FROM history WHERE id = $1", ReadEntry, id).SingleOrDefault();

    /// <summary>The entry of the run before, on the same link.</summary>
    private Previous? Before(HistoryEntry entry) =>
        Read(
            """
            SELECT id, outcome, over FROM history
            WHERE link_id = $1 AND kind = 'Run' AND ended IS NOT NULL AND id < $2 ORDER BY id DESC LIMIT 1
            """,
            r => new Previous(r.GetInt64(0), Name<RunOutcome>(r, 1), r.GetBoolean(2)), entry.LinkId, entry.Id).SingleOrDefault();

    private HashSet<HistoryItem> LeftUntil(Guid? linkId, long entryId) =>
        [.. Read("SELECT path, act, NULL, reason FROM history_left WHERE owner = $1 AND last = $2", ReadItem, linkId, entryId)];

    // Never one that was given before, also when its entry is gone.
    private long NewId() => Read("SELECT coalesce(max(seq), 0) + 1 FROM sqlite_sequence WHERE name = 'history'", r => r.GetInt64(0))[0];

    private static void AddEntry(Run run, long id, HistoryEntry entry) =>
        run(
            """
            INSERT INTO history (id, kind, started, ended, task_id, link_id, task_name, from_name, to_name, purpose, outcome,
                copied, replaced, removed, skipped, asked, to_first, missing, path, answer, since)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20, $21)
            """,
            [
                id, entry.Kind, entry.StartedUtc, entry.EndedUtc, entry.TaskId, entry.LinkId, entry.Task, entry.From, entry.To,
                entry.Purpose, entry.Outcome, entry.Copied, entry.Replaced, entry.Removed, entry.Skipped, entry.Asked,
                entry.ToFirst, entry.MissingBytes, entry.Path, entry.Answer, entry.SinceUtc,
            ]);

    private static void Add(Run run, HistoryNote? note)
    {
        if (note is { Item: var file })
        {
            run(
                "INSERT INTO history_item (history_id, number, seconds, path, act, side, reason) VALUES ($1, $2, $3, $4, $5, $6, $7)",
                [note.EntryId, note.Number, note.Seconds, file.Path, file.Act, file.Side, file.Reason]);
        }
    }

    private static HistoryEntry ReadEntry(SqliteDataReader r) => new(r.GetInt64(0), Name<HistoryKind>(r, 1), Time(r, 2)!.Value)
    {
        EndedUtc = Time(r, 3), TaskId = r.IsDBNull(4) ? null : r.GetGuid(4), LinkId = r.IsDBNull(5) ? null : r.GetGuid(5),
        Task = r.GetString(6), From = r.GetString(7), To = r.GetString(8),
        Purpose = r.IsDBNull(9) ? null : Name<TaskPurpose>(r, 9), Outcome = r.IsDBNull(10) ? null : Name<RunOutcome>(r, 10),
        Copied = r.GetInt32(11), Replaced = r.GetInt32(12), Removed = r.GetInt32(13), Skipped = r.GetInt32(14),
        Asked = r.GetInt32(15), ToFirst = r.GetInt32(16), MissingBytes = r.GetInt64(17), Path = Text(r, 18),
        Answer = Text(r, 19), SinceUtc = Time(r, 20),
    };

    private static HistoryItem ReadItem(SqliteDataReader r) =>
        new(r.GetString(0), Name<FileAct>(r, 1), r.IsDBNull(2) ? null : Name<Side>(r, 2), Text(r, 3) is { Length: > 0 } reason ? reason : null);

    private sealed record Previous(long Id, RunOutcome Outcome, bool IsOver);
}
