# Engine

Realizes A-CORE-1, A-SCAN-1 and A-COPY-1 in `src/BackSync.Core`; implements R-SCN-001 and a part of R-BAK-001.

```mermaid
flowchart LR
  O[(Original)] -->|FolderLister| S[FolderScanner]
  B[(Backup)] -->|FolderLister| S
  S -->|two scans| P[BackupPlanner]
  P -->|plan| E[SyncEngine]
  E -->|FileMover| B
```

| Symbol | What it does |
|---|---|
| `FolderLister` | lists one folder: names, sizes, times, attributes, and which items are links. It opens no file. `WindowsFolderLister` in `src/BackSync.Windows` adds the question to Windows whether a reparse point is a link |
| `FolderScanner` | walks through a place with a lister and decides what is an entry, what is skipped with a reason, and what is left out. See [listing](#listing-r-scn-001) |
| `BackupPlanner.Plan` | a pure function of two scans. It plans to make a folder, to copy or to replace; an action has no side, because it always concerns the backup (R-BAK-001.C1) |
| `SyncEngine.RunBackup` | scans, plans and copies, reports progress, goes on after a file that fails, and stops when asked |
| `StoredBackup` | the fixed task until tasks can be set up: keeps it in [the store](store.md), makes its two folders and has them marked, and at each run asks for [the places](places.md), runs the engine and records the start and the result |
| `FileMover` | the only code that writes. It copies to `<name>.backsync-part` and renames when the copy is complete, so a stopped copy never leaves half a file under its real name. It also writes the markers |

## Listing (R-SCN-001)

| Found | In the scan | Then |
|---|---|---|
| a file or folder | an entry with size, time in UTC and attributes (C1) | compared with the other side |
| a name of the common patterns, in any case; a folder with all that is in it | nothing (C3, C8) | not touched on either side, and not counted as skipped |
| a link: symbolic link, junction, disk mounted in a folder | skipped, `Link` (C4) | not followed; what has this path on the other side stays |
| a file with the attribute offline, recall on open or recall on data access | skipped, `OnlineOnly` (C5) | not opened, because reading would download it; its copy stays |
| a folder that cannot be listed completely | the folder, and skipped, `Unreadable` (C2) | nothing is planned for what is below it |
| the place itself cannot be listed | the place is absent, never empty | the run fails and nothing is copied |

**OneDrive marks all its files and folders as reparse points**, also those that are on the computer, and .NET shows
links in the same way. `WindowsFolderLister` therefore reads the tag of each reparse point with `FindFirstFileW`, which
does not open the file: only a tag with the "name surrogate" bit is a link (C9). If Windows gives no answer the item
counts as a link, so that nothing is concluded from it. On other systems every reparse point is a link.

Long paths (C6) work without a setting in Windows: .NET, and `WindowsFolderLister` itself, put `\\?\` before the path.

## Decisions in the code

- **The engine never makes the root of a backup.** One that is missing at the start of a run ends the run as failed.
- **The same or different** is decided by size and modified time, with 2 seconds of tolerance because FAT and exFAT
  store times less exactly. Upper and lower case are the same path.
- **A file that another program has open for writing** is skipped and copied by a later run.
- **A path that is a file on one side and a folder on the other** is skipped and reported.
- **Files that only the backup has** are left alone. See [what is not built yet](../open.md).
