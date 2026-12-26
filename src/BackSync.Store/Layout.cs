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
    ];
}
