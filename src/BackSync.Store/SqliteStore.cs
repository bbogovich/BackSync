using System.Data;
using System.Globalization;
using System.Text.Json;
using BackSync.Core;
using Microsoft.Data.Sqlite;

namespace BackSync.Store;

/// <summary>The store as one SQLite database (A-STORE-1, ADR-6).</summary>
public sealed partial class SqliteStore : IStore, IHistoryStore
{
    private const string FileName = "backsync.db";

    // Result codes of SQLite that mean the file itself is bad, and not, say, that the disk is full.
    private const int Corrupt = 11;
    private const int NotADatabase = 26;

    private readonly SqliteConnection _connection;
    private readonly Lock _lock = new();

    private SqliteStore(SqliteConnection connection) => _connection = connection;

    /// <summary>Opens the database in the folder, or makes it. A damaged one is set aside and replaced by an empty one.</summary>
    public static StoreOpening Open(string folder, TimeProvider time) => Open(folder, time, Layout.Steps);

    internal static StoreOpening Open(string folder, TimeProvider time, IReadOnlyList<string> steps)
    {
        var path = Path.Combine(folder, FileName);
        try
        {
            Directory.CreateDirectory(folder);
            try
            {
                return OpenFile(path, steps);
            }
            catch (SqliteException e) when (e.SqliteErrorCode is Corrupt or NotADatabase)
            {
                var copy = SetAside(path, time);
                return OpenFile(path, steps) with { State = StoreState.StartedAgain, DamagedCopy = copy, Error = e };
            }
        }
        catch (Exception e) when (e is SqliteException or IOException or UnauthorizedAccessException)
        {
            return new StoreOpening(StoreState.Unavailable, path, Error: e);
        }
    }

    public IReadOnlyList<Place> GetPlaces() =>
        Read(
            "SELECT id, name, kind, location, last_seen, has_marker, drive_id FROM place ORDER BY name, id",
            r => new Place(r.GetGuid(0), r.GetString(1), Name<PlaceKind>(r, 2), r.GetString(3), Time(r, 4), r.GetBoolean(5),
                r.IsDBNull(6) ? null : r.GetGuid(6)));

    public void SavePlace(Place place) =>
        Write(run => run(
            """
            INSERT INTO place (id, name, kind, location, last_seen, has_marker, drive_id) VALUES ($1, $2, $3, $4, $5, $6, $7)
            ON CONFLICT (id) DO UPDATE SET
                name = excluded.name, kind = excluded.kind, location = excluded.location,
                last_seen = excluded.last_seen, has_marker = excluded.has_marker,
                drive_id = excluded.drive_id
            """,
            [place.Id, place.Name, place.Kind, place.Location, place.LastSeenUtc, place.HasMarker, place.DriveId]));

    public void RemovePlace(Guid placeId) => Write(run => run("DELETE FROM place WHERE id = $1", [placeId]));

    public IReadOnlyList<Drive> GetDrives() =>
        Read(
            """
            SELECT id, name, partition_name, partition_serial, hardware_serial, model, format, size, off_site, last_letter
            FROM drive ORDER BY name, id
            """,
            r => new Drive(
                r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3), Text(r, 4), Text(r, 5), r.GetString(6),
                r.GetInt64(7), r.GetBoolean(8), Text(r, 9)));

    public void SaveDrive(Drive drive) => Write(run => Save(run, drive));

    public void ReplaceDrive(Guid replacedId, Drive drive, DateTime nowUtc) =>
        Write(run =>
        {
            const string Links =
                "SELECT l.id FROM link l JOIN place p ON p.id = l.destination_id WHERE p.drive_id = $1";
            Save(run, drive);
            run($"DELETE FROM baseline WHERE link_id IN ({Links})", [replacedId]);
            run($"DELETE FROM run WHERE link_id IN ({Links})", [replacedId]);
            run($"DELETE FROM recent_change WHERE link_id IN ({Links})", [replacedId]);
            run($"DELETE FROM waiting_change WHERE link_id IN ({Links})", [replacedId]);
            run($"DELETE FROM question WHERE link_id IN ({Links})", [replacedId]);
            run(
                $"""
                UPDATE link SET matched = 0, last_run = NULL, last_success = NULL, reminded = NULL, created = $2
                WHERE id IN ({Links})
                """,
                [replacedId, nowUtc]);

            // With has_marker, an original that was known by its path alone is away until it is chosen again.
            run("UPDATE place SET drive_id = $2, has_marker = 1 WHERE drive_id = $1", [replacedId, drive.Id]);
            run("DELETE FROM drive WHERE id = $1", [replacedId]);
        });

    public IReadOnlyList<DriveEvidence> GetLeftAlone() =>
        Read(
            "SELECT drive_id, marker_id, partition_serial, hardware_serial FROM left_alone",
            r => new DriveEvidence(
                r.GetGuid(0), r.GetString(1).Length == 0 ? null : r.GetGuid(1), r.GetString(2),
                r.GetString(3) is { Length: > 0 } serial ? serial : null));

    public void LeaveAlone(DriveEvidence evidence) =>
        Write(run => run(
            "INSERT OR IGNORE INTO left_alone (drive_id, marker_id, partition_serial, hardware_serial) VALUES ($1, $2, $3, $4)",
            [
                evidence.DriveId, evidence.MarkerId is { } id ? Id(id) : "", evidence.PartitionSerial,
                evidence.HardwareSerial ?? "",
            ]));

    public IReadOnlyList<SyncTask> GetTasks()
    {
        lock (_lock)
        {
            var links = Read(
                """
                SELECT task_id, id, destination_id, remind_days, created, matched, last_run, last_success, reminded
                FROM link ORDER BY position
                """,
                r => (Task: r.GetGuid(0), Link: new Link(
                    r.GetGuid(1), r.GetGuid(2), r.GetInt32(3), Time(r, 4)!.Value, r.GetBoolean(5), Time(r, 6), Time(r, 7),
                    Time(r, 8))))
                .ToLookup(l => l.Task, l => l.Link);
            return Read(
                """
                SELECT id, name, purpose, mode, repeat, keep_days, exclude, paused, source_id
                FROM task ORDER BY rowid
                """,
                r => new SyncTask(
                    r.GetGuid(0),
                    r.GetString(1),
                    Name<TaskPurpose>(r, 2),
                    Name<TaskMode>(r, 3),
                    r.IsDBNull(4) ? null : Name<RepeatEvery>(r, 4),
                    r.GetInt32(5),
                    JsonSerializer.Deserialize<string[]>(r.GetString(6)) ?? [],
                    r.GetBoolean(7),
                    r.GetGuid(8),
                    [.. links[r.GetGuid(0)]]));
        }
    }

    public void RemoveTask(Guid taskId) => Write(run => run("DELETE FROM task WHERE id = $1", [taskId]));

    public AppSettings GetSettings() =>
        Read(
            "SELECT paused_since, pause_reminded, easy_on_battery, keep_days, leave_out_temporary, leave_out, computer_id FROM setting",
            r => new AppSettings(Time(r, 0), r.GetBoolean(1), r.GetBoolean(2))
            {
                KeepDays = r.GetInt32(3),
                LeaveOut = new(r.GetBoolean(4), JsonSerializer.Deserialize<string[]>(r.GetString(5)) ?? []),
                ComputerId = r.IsDBNull(6) ? null : r.GetGuid(6),
            })[0];

    public void ChangeSettings(Func<AppSettings, AppSettings> change)
    {
        lock (_lock)
        {
            var now = change(GetSettings());
            Write(run => run(
                "UPDATE setting SET paused_since = $1, pause_reminded = $2, easy_on_battery = $3, keep_days = $4, "
                + "leave_out_temporary = $5, leave_out = $6, computer_id = $7",
                [
                    now.PausedSinceUtc, now.IsPauseReminded, now.IsEasyOnBattery, now.KeepDays, now.LeaveOut.Temporary,
                    JsonSerializer.Serialize(now.LeaveOut.Names), now.ComputerId,
                ]));
        }
    }

    public void SaveTask(SyncTask task)
    {
        lock (_lock)
        {
            var known = GetTasks().FirstOrDefault(t => t.Id == task.Id);
            Save(task, [.. task.Links.Where(l => known?.Links.FirstOrDefault(k => k.Id == l.Id) is { } before
                && (known.SourceId != task.SourceId || before.DestinationId != l.DestinationId)).Select(l => l.Id)]);
        }
    }

    /// <param name="moved">
    /// The links that now join other folders. What was agreed on with a folder says nothing about another one, so they
    /// start again and need the first match, whatever the task says (R-SYN-002.C9, R-BAK-001.C7).
    /// </param>
    private void Save(SyncTask task, HashSet<Guid> moved) =>
        Write(run =>
        {
            foreach (var link in moved)
            {
                foreach (var table in (string[])["baseline", "run", "recent_change", "waiting_change", "question"])
                {
                    run($"DELETE FROM {table} WHERE link_id = $1", [link]);
                }

                run("UPDATE link SET last_run = NULL, last_success = NULL, reminded = NULL WHERE id = $1", [link]);
            }

            run(
                """
                INSERT INTO task (id, name, purpose, mode, repeat, keep_days, exclude, paused, source_id)
                VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)
                ON CONFLICT (id) DO UPDATE SET
                    name = excluded.name, purpose = excluded.purpose, mode = excluded.mode, repeat = excluded.repeat,
                    keep_days = excluded.keep_days, exclude = excluded.exclude, paused = excluded.paused,
                    source_id = excluded.source_id
                """,
                [
                    task.Id, task.Name, task.Purpose, task.Mode, task.Repeat, task.KeepDays,
                    JsonSerializer.Serialize(task.Exclude), task.Paused, task.SourceId,
                ]);
            run(
                "DELETE FROM link WHERE task_id = $1 AND id NOT IN (SELECT value FROM json_each($2))",
                [task.Id, JsonSerializer.Serialize(task.Links.Select(l => Id(l.Id)))]);
            for (var i = 0; i < task.Links.Count; i++)
            {
                var link = task.Links[i];
                run(
                    """
                    INSERT INTO link (id, task_id, position, destination_id, remind_days, matched, created)
                    VALUES ($1, $2, $3, $4, $5, $6, $7)
                    ON CONFLICT (id) DO UPDATE SET
                        position = excluded.position, destination_id = excluded.destination_id,
                        remind_days = excluded.remind_days, matched = excluded.matched
                    """,
                    [
                        link.Id, task.Id, i, link.DestinationId, link.RemindDays,
                        link.Matched && !moved.Contains(link.Id), link.CreatedUtc,
                    ]);
            }
        });

    public IReadOnlyList<BaselineEntry> GetBaseline(Guid linkId) =>
        Read(
            "SELECT path, is_folder, size_a, time_a, size_b, time_b, hash, brought_back FROM baseline WHERE link_id = $1 ORDER BY path_key",
            r => new BaselineEntry(
                r.GetString(0), r.GetBoolean(1), r.GetInt64(2), Time(r, 3)!.Value, r.GetInt64(4), Time(r, 5)!.Value,
                r.IsDBNull(6) ? null : r.GetString(6))
            {
                BroughtBack = r.IsDBNull(7) ? null : Enum.Parse<Side>(r.GetString(7)),
            },
            linkId);

    public void SaveBaseline(Guid linkId, IEnumerable<BaselineEntry> entries, HistoryNote? note = null) =>
        Write(run =>
        {
            Add(run, note);
            foreach (var e in entries)
            {
                run(
                    """
                    INSERT OR REPLACE INTO baseline
                        (link_id, path_key, path, is_folder, size_a, time_a, size_b, time_b, hash, brought_back)
                    VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)
                    """,
                    [linkId, PathNames.Key(e.Path), e.Path, e.IsFolder, e.SizeA, e.TimeAUtc, e.SizeB, e.TimeBUtc, e.Hash, e.BroughtBack?.ToString()]);
            }
        });

    public void RemoveFromBaseline(Guid linkId, IEnumerable<string> paths, HistoryNote? note = null) =>
        Write(run =>
        {
            Add(run, note);
            foreach (var path in paths)
            {
                run("DELETE FROM baseline WHERE link_id = $1 AND path_key = $2", [linkId, PathNames.Key(path)]);
            }
        });

    public IReadOnlyList<SidePath> GetRecentChanges(Guid linkId, DateTime sinceUtc) =>
        Read(
            "SELECT arose, path FROM recent_change WHERE link_id = $1 AND changed >= $2 ORDER BY arose, path_key",
            r => new SidePath(Name<Side>(r, 0), r.GetString(1)), linkId, sinceUtc);

    // Older ones no longer count; they go with the next one, so that the table stays small.
    public void AddRecentChange(Guid linkId, SidePath change, DateTime nowUtc) =>
        Write(run =>
        {
            run("DELETE FROM recent_change WHERE link_id = $1 AND changed < $2", [linkId, nowUtc - LargeChange.Together]);
            run(
                "INSERT OR REPLACE INTO recent_change (link_id, arose, path_key, path, changed) VALUES ($1, $2, $3, $4, $5)",
                [linkId, change.Arose, PathNames.Key(change.Path), change.Path, nowUtc]);
        });

    public void ForgetRecentChanges(Guid linkId) =>
        Write(run => run("DELETE FROM recent_change WHERE link_id = $1", [linkId]));

    public IReadOnlyList<SidePath> GetWaiting(Guid linkId) =>
        Read(
            "SELECT arose, path FROM waiting_change WHERE link_id = $1 ORDER BY arose, path_key",
            r => new SidePath(Name<Side>(r, 0), r.GetString(1)), linkId);

    public void SetWaiting(Guid linkId, IEnumerable<SidePath> files) =>
        Write(run =>
        {
            run("DELETE FROM waiting_change WHERE link_id = $1", [linkId]);
            foreach (var file in files)
            {
                run(
                    "INSERT OR REPLACE INTO waiting_change (link_id, arose, path_key, path) VALUES ($1, $2, $3, $4)",
                    [linkId, file.Arose, PathNames.Key(file.Path), file.Path]);
            }
        });

    // Recorded as stopped until it has an end, so that a run that is cut off reads as stopped (M-RUN-1.I1).
    public IReadOnlyList<OpenQuestion> GetQuestions() =>
        Read(
            """
            SELECT id, link_id, kind, path, raised, answer,
                path_a, is_folder_a, size_a, time_a, path_b, is_folder_b, size_b, time_b
            FROM question ORDER BY raised, path_key
            """,
            r => new OpenQuestion(
                r.GetGuid(0), r.GetGuid(1), new SyncQuestion(Name<QuestionKind>(r, 2), r.GetString(3), State(r, 6), State(r, 10)),
                Time(r, 4)!.Value, r.IsDBNull(5) ? null : Name<FileAnswer>(r, 5)));

    public void SaveQuestion(OpenQuestion question, HistoryNote? note = null)
    {
        var (kind, path, a, b) = question.Asked;
        Write(run =>
        {
            Add(run, note);
            run(
            """
            INSERT OR REPLACE INTO question
                (link_id, path_key, path, id, kind, raised, answer,
                 path_a, is_folder_a, size_a, time_a, path_b, is_folder_b, size_b, time_b)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15)
            """,
            [
                question.LinkId, PathNames.Key(path), path, question.Id, kind, question.RaisedUtc, question.Answer,
                a?.Path, a?.IsFolder, a?.Size, a?.ModifiedUtc, b?.Path, b?.IsFolder, b?.Size, b?.ModifiedUtc,
            ]);
        });
    }

    public void RemoveQuestion(Guid questionId) => Write(run => run("DELETE FROM question WHERE id = $1", [questionId]));

    public bool AnswerQuestion(Guid questionId, FileAnswer answer)
    {
        lock (_lock)
        {
            Write(run => run("UPDATE question SET answer = $2 WHERE id = $1", [questionId, answer]));
            return Read("SELECT 1 FROM question WHERE id = $1", r => r.GetInt32(0), questionId).Count > 0;
        }
    }

    public void StartRun(Guid runId, Guid linkId, DateTime startedUtc) =>
        Write(run => run(
            "INSERT INTO run (id, link_id, started, outcome, copied, replaced) VALUES ($1, $2, $3, $4, 0, 0)",
            [runId, linkId, startedUtc, RunOutcome.Stopped]));

    public void FinishRun(Guid runId, DateTime endedUtc, RunResult result) =>
        Write(run =>
        {
            run(
                "UPDATE run SET ended = $2, outcome = $3, copied = $4, replaced = $5, skipped = $6 WHERE id = $1",
                [runId, endedUtc, result.Outcome, result.Copied, result.Replaced, result.Skipped.Count]);
            run(
                """
                UPDATE link SET last_run = $2, last_success = CASE WHEN $3 THEN $2 ELSE last_success END
                WHERE id = (SELECT link_id FROM run WHERE id = $1)
                """,
                [runId, endedUtc, result.Outcome == RunOutcome.Complete]);
        });

    public void SetReminded(Guid linkId, DateTime remindedUtc) =>
        Write(run => run("UPDATE link SET reminded = $2 WHERE id = $1", [linkId, remindedUtc]));

    public StoredRun? GetLastRun(Guid linkId) => LastRun(linkId, "");

    public StoredRun? GetLastFinishedRun(Guid linkId) => LastRun(linkId, "AND outcome IN ('Complete', 'CompleteWithSkips')");

    /// <summary>The order of the rows counts and not the times: the clock can be set back.</summary>
    private StoredRun? LastRun(Guid linkId, string which) =>
        Read(
            $"""
            SELECT id, started, ended, outcome, copied, replaced, skipped FROM run
            WHERE link_id = $1 {which} ORDER BY rowid DESC LIMIT 1
            """,
            r => new StoredRun(
                r.GetGuid(0), linkId, Time(r, 1)!.Value, Time(r, 2), Name<RunOutcome>(r, 3), r.GetInt32(4), r.GetInt32(5),
                r.IsDBNull(6) ? null : r.GetInt32(6)),
            linkId).SingleOrDefault();

    public void RemoveRun(Guid runId) => Write(run => run("DELETE FROM run WHERE id = $1", [runId]));

    /// <summary>How the database keeps its commits, as SQLite reports it.</summary>
    internal (string Journal, long Synchronous) Durability() =>
        (Read("PRAGMA journal_mode", r => r.GetString(0))[0], Read("PRAGMA synchronous", r => r.GetInt64(0))[0]);

    public void Dispose()
    {
        lock (_lock)
        {
            _connection.Dispose();
        }
    }

    private static StoreOpening OpenFile(string path, IReadOnlyList<string> steps)
    {
        // Without pooling the file is closed when the store is, so a damaged one can be renamed.
        // Another program that holds the file, such as a virus scanner, gets a few seconds to let go.
        var settings = new SqliteConnectionStringBuilder
        {
            DataSource = path, Pooling = false, ForeignKeys = true, DefaultTimeout = 3,
        };
        var connection = new SqliteConnection(settings.ToString());
        var store = new SqliteStore(connection);
        try
        {
            connection.Open();
            connection.CreateFunction<string, string>("path_key_of", PathNames.Key, isDeterministic: true); // for the layout
            var version = store.Read("PRAGMA user_version", r => r.GetInt32(0))[0];
            if (version > steps.Count)
            {
                store.Dispose();
                return new StoreOpening(StoreState.TooNew, path);
            }

            var problem = store.Read("PRAGMA quick_check(1)", r => r.GetString(0))[0];
            if (problem != "ok")
            {
                throw new SqliteException(problem, Corrupt);
            }

            // FULL writes each commit through to the disk before it returns; with WAL that is one write (C2).
            _ = store.Read("PRAGMA journal_mode = WAL", r => r.GetString(0));
            _ = store.Read("PRAGMA synchronous = FULL", _ => 0);
            if (version < steps.Count)
            {
                store.Write(run =>
                {
                    foreach (var step in steps.Skip(version))
                    {
                        run(step, []);
                    }

                    run(string.Create(CultureInfo.InvariantCulture, $"PRAGMA user_version = {steps.Count}"), []);
                });
            }

            store.SettleAtStart();
            return new StoreOpening(StoreState.Ready, path, store);
        }
        catch
        {
            store.Dispose();
            throw;
        }
    }

    /// <summary>Renames the damaged database and returns its new path.</summary>
    private static string SetAside(string path, TimeProvider time)
    {
        var copy = Path.Combine(
            Path.GetDirectoryName(path)!,
            string.Create(CultureInfo.InvariantCulture, $"backsync-damaged-{time.GetLocalNow():yyyyMMdd-HHmmss}.db"));

        // The database last: if this is cut off, a new database never meets the old one's log.
        foreach (var suffix in (string[])["-wal", "-shm", ""])
        {
            if (File.Exists(path + suffix))
            {
                File.Move(path + suffix, copy + suffix);
            }
        }

        return copy;
    }

    private delegate void Run(string sql, object?[] values);

    /// <summary>Makes the changes in one transaction. They are on the disk when this returns.</summary>
    private void Write(Action<Run> change)
    {
        lock (_lock)
        {
            using var transaction = _connection.BeginTransaction();
            SqliteCommand? last = null;
            try
            {
                change((sql, values) =>
                {
                    // Many entries in a row use the same statement, which is then prepared once.
                    if (last?.CommandText != sql)
                    {
                        last?.Dispose();
                        last = Command(sql, transaction);
                    }

                    Bind(last, values);
                    last.ExecuteNonQuery();
                });
            }
            finally
            {
                last?.Dispose();
            }

            transaction.Commit();
        }
    }

    private List<T> Read<T>(string sql, Func<SqliteDataReader, T> read, params object?[] values)
    {
        lock (_lock)
        {
            using var command = Command(sql, null);
            Bind(command, values);
            using var reader = command.ExecuteReader();
            var rows = new List<T>();
            while (reader.Read())
            {
                rows.Add(read(reader));
            }

            return rows;
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Security", "CA2100", Justification = "Every statement is a constant of this assembly.")]
    private SqliteCommand Command(string sql, SqliteTransaction? transaction) =>
        new(sql, _connection, transaction);

    private static void Bind(SqliteCommand command, object?[] values)
    {
        command.Parameters.Clear();
        for (var i = 0; i < values.Length; i++)
        {
            command.Parameters.AddWithValue(
                string.Create(CultureInfo.InvariantCulture, $"${i + 1}"),
                values[i] switch
                {
                    null => DBNull.Value,
                    Guid id => Id(id),
                    Enum name => name.ToString(),
                    DateTime time => time.Ticks,
                    var other => other,
                });
        }
    }

    private static void Save(Run run, Drive drive) =>
        run(
            """
            INSERT INTO drive
                (id, name, partition_name, partition_serial, hardware_serial, model, format, size, off_site, last_letter)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)
            ON CONFLICT (id) DO UPDATE SET
                name = excluded.name, partition_name = excluded.partition_name,
                partition_serial = excluded.partition_serial, hardware_serial = excluded.hardware_serial,
                model = excluded.model, format = excluded.format, size = excluded.size, off_site = excluded.off_site,
                last_letter = excluded.last_letter
            """,
            [
                drive.Id, drive.Name, drive.PartitionName, drive.PartitionSerial, drive.HardwareSerial, drive.Model,
                drive.Format, drive.Size, drive.OffSite, drive.LastLetter,
            ]);

    /// <summary>What a side held, in four columns that are all empty when it held nothing.</summary>
    private static FileEntry? State(SqliteDataReader reader, int column) => reader.IsDBNull(column)
        ? null
        : new(reader.GetString(column), reader.GetBoolean(column + 1), reader.GetInt64(column + 2), Time(reader, column + 3)!.Value);

    private static string? Text(SqliteDataReader reader, int column) =>
        reader.IsDBNull(column) ? null : reader.GetString(column);

    private static string Id(Guid id) => id.ToString("D");

    private static T Name<T>(SqliteDataReader reader, int column)
        where T : struct, Enum => Enum.Parse<T>(reader.GetString(column));

    private static DateTime? Time(SqliteDataReader reader, int column) =>
        reader.IsDBNull(column) ? null : new DateTime(reader.GetInt64(column), DateTimeKind.Utc);
}
