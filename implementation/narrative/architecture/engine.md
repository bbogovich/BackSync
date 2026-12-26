# Engine

Realizes A-CORE-1, A-SCAN-1 and A-COPY-1 in `src/BackSync.Core`; implements a part of R-BAK-001.

```mermaid
flowchart LR
  O[(Original)] -->|FolderScanner| P[BackupPlanner]
  B[(Backup)] -->|FolderScanner| P
  P -->|plan| E[SyncEngine]
  E -->|FileMover| B
```

| Symbol | What it does |
|---|---|
| `FolderScanner` | lists every file and folder with size and modified time. Links are not followed; a folder that cannot be read is reported, not left out silently. A root that cannot be read makes the place absent, never empty. BackSync's own folder `.backsync` is left out at every level, so a marker is never copied |
| `BackupPlanner.Plan` | a pure function of two scans. It plans to make a folder, to copy or to replace; an action has no side, because it always concerns the backup (R-BAK-001.C1) |
| `SyncEngine.RunBackup` | scans, plans and copies, reports progress, goes on after a file that fails, and stops when asked |
| `StoredBackup` | the fixed task until tasks can be set up: keeps it in [the store](store.md), makes its two folders and has them marked, and at each run asks for [the places](places.md), runs the engine and records the start and the result |
| `FileMover` | the only code that writes. It copies to `<name>.backsync-part` and renames when the copy is complete, so a stopped copy never leaves half a file under its real name. It also writes the markers |

## Decisions in the code

- **The engine never makes the root of a backup.** One that is missing at the start of a run ends the run as failed.
- **The same or different** is decided by size and modified time, with 2 seconds of tolerance because FAT and exFAT
  store times less exactly. Upper and lower case are the same path.
- **A file that another program has open for writing** is skipped and copied by a later run.
- **A path that is a file on one side and a folder on the other** is skipped and reported.
- **Files that only the backup has** are left alone. See [what is not built yet](../open.md).
