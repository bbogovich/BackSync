namespace BackSync.Store;

/// <summary>
/// The versions of the database's layout: step n leads from version n to n + 1. A step that was released is
/// never changed; a new version is a new step (R-DAT-001.C8).
/// </summary>
internal static class Layout
{
    public static IReadOnlyList<string> Steps { get; } =
    [
        // Times are ticks in UTC. Enumerations are stored by name, so those names are part of the layout.
        """
        CREATE TABLE place (
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            kind TEXT NOT NULL,
            location TEXT NOT NULL,
            last_seen INTEGER
        ) STRICT;

        CREATE TABLE task (
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            purpose TEXT NOT NULL,
            mode TEXT NOT NULL,
            repeat TEXT,
            keep_days INTEGER NOT NULL,
            exclude TEXT NOT NULL, -- a JSON list
            paused INTEGER NOT NULL,
            source_id TEXT NOT NULL REFERENCES place (id)
        ) STRICT;

        CREATE TABLE link (
            id TEXT PRIMARY KEY,
            task_id TEXT NOT NULL REFERENCES task (id) ON DELETE CASCADE,
            position INTEGER NOT NULL,
            destination_id TEXT NOT NULL REFERENCES place (id),
            remind_days INTEGER NOT NULL,
            matched INTEGER NOT NULL,
            last_run INTEGER,
            last_success INTEGER
        ) STRICT;

        CREATE INDEX link_task ON link (task_id);

        -- path_key is the path in upper case: NOCASE of SQLite knows only the letters A to Z (M-FIL-1.I2)
        CREATE TABLE baseline (
            link_id TEXT NOT NULL REFERENCES link (id) ON DELETE CASCADE,
            path_key TEXT NOT NULL,
            path TEXT NOT NULL,
            is_folder INTEGER NOT NULL,
            size_a INTEGER NOT NULL,
            time_a INTEGER NOT NULL,
            size_b INTEGER NOT NULL,
            time_b INTEGER NOT NULL,
            hash TEXT,
            PRIMARY KEY (link_id, path_key)
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE run (
            id TEXT PRIMARY KEY,
            link_id TEXT NOT NULL REFERENCES link (id) ON DELETE CASCADE,
            started INTEGER NOT NULL,
            ended INTEGER,
            outcome TEXT NOT NULL,
            copied INTEGER NOT NULL,
            replaced INTEGER NOT NULL
        ) STRICT;

        CREATE INDEX run_link ON run (link_id, started);
        """,

        // The places of the first layout were not marked.
        "ALTER TABLE place ADD COLUMN has_marker INTEGER NOT NULL DEFAULT 0;",

        // When a link was made was not stored: it counts from its first run, or from now (in ticks). How many files
        // a run left as they are was not either; it stays unknown.
        """
        ALTER TABLE link ADD COLUMN created INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE link ADD COLUMN reminded INTEGER;
        ALTER TABLE run ADD COLUMN skipped INTEGER;
        UPDATE link SET created = coalesce(
            (SELECT min(started) FROM run WHERE link_id = link.id), unixepoch() * 10000000 + 621355968000000000);
        """,

        // Drives, and what the user said is none of them. An empty text stands for a number that is not there: NULL
        // would never be equal in the key.
        """
        CREATE TABLE drive (
            id TEXT PRIMARY KEY,
            name TEXT NOT NULL,
            partition_name TEXT NOT NULL,
            partition_serial TEXT NOT NULL,
            hardware_serial TEXT,
            model TEXT,
            format TEXT NOT NULL,
            size INTEGER NOT NULL,
            off_site INTEGER NOT NULL,
            last_letter TEXT
        ) STRICT;

        CREATE TABLE left_alone (
            drive_id TEXT NOT NULL REFERENCES drive (id) ON DELETE CASCADE,
            marker_id TEXT NOT NULL,
            partition_serial TEXT NOT NULL,
            hardware_serial TEXT NOT NULL,
            PRIMARY KEY (drive_id, marker_id, partition_serial, hardware_serial)
        ) STRICT, WITHOUT ROWID;

        ALTER TABLE place ADD COLUMN drive_id TEXT REFERENCES drive (id);
        """,

        // The key is in Unicode form C as well since R-CPY-003.C4. Two names that are one now become one entry.
        "UPDATE OR REPLACE baseline SET path_key = path_key_of(path) WHERE path_key <> path_key_of(path);",

        // Large changes (R-SAF-002): what runs have removed or replaced lately, and what waits for the user. The side is
        // the one on which the change arose.
        """
        CREATE TABLE recent_change (
            link_id TEXT NOT NULL REFERENCES link (id) ON DELETE CASCADE,
            arose TEXT NOT NULL,
            path_key TEXT NOT NULL,
            path TEXT NOT NULL,
            changed INTEGER NOT NULL,
            PRIMARY KEY (link_id, arose, path_key)
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE waiting_change (
            link_id TEXT NOT NULL REFERENCES link (id) ON DELETE CASCADE,
            arose TEXT NOT NULL,
            path_key TEXT NOT NULL,
            path TEXT NOT NULL,
            PRIMARY KEY (link_id, arose, path_key)
        ) STRICT, WITHOUT ROWID;
        """,

        // Questions about files (R-SAF-001): what each side held when the user was asked, nothing for a side without
        // the file, and the answer until it is carried out.
        """
        CREATE TABLE question (
            link_id TEXT NOT NULL REFERENCES link (id) ON DELETE CASCADE,
            path_key TEXT NOT NULL,
            path TEXT NOT NULL,
            id TEXT NOT NULL UNIQUE,
            kind TEXT NOT NULL,
            raised INTEGER NOT NULL,
            path_a TEXT,
            is_folder_a INTEGER,
            size_a INTEGER,
            time_a INTEGER,
            path_b TEXT,
            is_folder_b INTEGER,
            size_b INTEGER,
            time_b INTEGER,
            answer TEXT,
            PRIMARY KEY (link_id, path_key)
        ) STRICT, WITHOUT ROWID;
        """,

        // What holds for all tasks together (R-RUN-002.C6, R-RUN-001.C6): always one row.
        """
        CREATE TABLE setting (
            id INTEGER PRIMARY KEY CHECK (id = 1),
            paused_since INTEGER,
            pause_reminded INTEGER NOT NULL DEFAULT 0,
            easy_on_battery INTEGER NOT NULL DEFAULT 1
        ) STRICT;
        INSERT INTO setting (id) VALUES (1);
        """,

        // The last run of a link is the row added last, whatever the clock said (R-CHK-002.C5). The index holds the
        // order of the rows by itself.
        "DROP INDEX run_link; CREATE INDEX run_link ON run (link_id);",

        // The side to which the user brought a path back; it is new there for the other side (R-RST-002.C7).
        "ALTER TABLE baseline ADD COLUMN brought_back TEXT;",

        // The history (R-HLT-002). It refers to no task and no link, and holds their names as they were, because it
        // outlives them. An entry without an end is going on, or was cut off. "over" says that what this one had left
        // was answered, put back or gone since, so that the same files are news when they are left again. The files of
        // an entry are what was done, each noted with the baseline; "history_left" holds what the runs from "first" to
        // "last" of a link left as it is, once for all of them, and with an empty owner what a single other entry left.
        // "history_away" is no entry but the state from which it follows that something is back.
        """
        CREATE TABLE history (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            kind TEXT NOT NULL,
            started INTEGER NOT NULL,
            ended INTEGER,
            task_id TEXT,
            link_id TEXT,
            task_name TEXT NOT NULL,
            from_name TEXT NOT NULL,
            to_name TEXT NOT NULL,
            purpose TEXT,
            outcome TEXT,
            copied INTEGER NOT NULL,
            replaced INTEGER NOT NULL,
            removed INTEGER NOT NULL,
            skipped INTEGER NOT NULL,
            asked INTEGER NOT NULL,
            to_first INTEGER NOT NULL,
            missing INTEGER NOT NULL,
            path TEXT,
            answer TEXT,
            since INTEGER,
            over INTEGER NOT NULL DEFAULT 0
        ) STRICT;

        CREATE INDEX history_link ON history (link_id);

        CREATE TABLE history_item (
            history_id INTEGER NOT NULL REFERENCES history (id) ON DELETE CASCADE,
            number INTEGER NOT NULL,
            seconds INTEGER NOT NULL,
            path TEXT NOT NULL,
            act TEXT NOT NULL,
            side TEXT,
            reason TEXT,
            PRIMARY KEY (history_id, number)
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE history_left (
            owner TEXT NOT NULL,
            path TEXT NOT NULL,
            act TEXT NOT NULL,
            reason TEXT NOT NULL,
            first INTEGER NOT NULL,
            last INTEGER NOT NULL,
            PRIMARY KEY (owner, path, act, reason, first)
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE history_away (
            name_key TEXT PRIMARY KEY,
            since INTEGER NOT NULL
        ) STRICT, WITHOUT ROWID;
        """,
        """
        CREATE TABLE drive_check (
            target TEXT PRIMARY KEY,
            started INTEGER,
            part TEXT NOT NULL DEFAULT '',
            path TEXT NOT NULL DEFAULT '',
            files INTEGER NOT NULL DEFAULT 0,
            bytes INTEGER NOT NULL DEFAULT 0,
            unjudged INTEGER NOT NULL DEFAULT 0,
            total_files INTEGER NOT NULL DEFAULT 0,
            total_bytes INTEGER NOT NULL DEFAULT 0,
            reminded INTEGER,
            last_started INTEGER,
            last_ended INTEGER,
            last_files INTEGER,
            last_bytes INTEGER,
            last_damaged INTEGER,
            last_unjudged INTEGER
        ) STRICT, WITHOUT ROWID;

        CREATE TABLE drive_damage (
            target TEXT NOT NULL REFERENCES drive_check (target) ON DELETE CASCADE,
            part TEXT NOT NULL,
            path_key TEXT NOT NULL,
            path TEXT NOT NULL,
            task TEXT NOT NULL,
            taken INTEGER,
            folder TEXT NOT NULL,
            reason TEXT NOT NULL,
            PRIMARY KEY (target, part, path_key)
        ) STRICT, WITHOUT ROWID;
        """,
        """
        ALTER TABLE setting ADD COLUMN keep_days INTEGER NOT NULL DEFAULT 30;
        ALTER TABLE setting ADD COLUMN leave_out_temporary INTEGER NOT NULL DEFAULT 1;
        ALTER TABLE setting ADD COLUMN leave_out TEXT NOT NULL DEFAULT '[]';
        ALTER TABLE setting ADD COLUMN computer_id TEXT;
        """,
    ];
}
