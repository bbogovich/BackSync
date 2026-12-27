# Settings and a new computer

What holds for all tasks, which files are left out, the copy of the settings on each backup drive, and loading it on another computer
(A-STORE-1, R-DAT-001, R-SCN-001, SCR-SET-01, DLG-SET-01, DLG-SET-02). Nothing here was tried on Windows yet: [points 200 to 211](../open.md).

| Symbol | What it does |
|---|---|
| `AppSettings` | pause, battery, days for new tasks, names to leave out, and the identity of this computer (M-SET-1) |
| `LeaveOutRules` | which names are left out, and whether a name may be put on the list |
| `CopiedSettings` | what a copy holds, as JSON, and the check of one that is read |
| `SettingsFiles` | the files `.backsync-drive/settings-<computer id>.json` of a drive |
| `SettingsCopies` | writes the copy on each connected drive that holds a backup, when it is missing or out of date |
| `SettingsLoader` | finds copies, says what one would bring in (`Plan`), and brings it in (`Load`) |
| `SettingsViewModel`, `SettingsView` | the page (SCR-SET-01) |
| `LoadSettingsViewModel`, `LoadSettingsDialog` | "Load settings from a drive" (DLG-SET-01) |
| `AboutViewModel`, `AboutDialog` | version, licences and the report for someone who helps (DLG-SET-02) |

## Files to leave out (R-SCN-001.C3, C8, C10)

A name is compared with the name of every file and every folder at every level, never with a path, in upper and lower case alike.
`*.iso` therefore stands for all files whose names end in ".iso", and also for a folder called so, with all that is in it.
There are three groups:

- **always**: BackSync's own folders and files, `$RECYCLE.BIN` and `System Volume Information`
- **temporary files**, with a switch: `~$*`, `*.tmp`, `Thumbs.db`, `desktop.ini`, `.DS_Store`, `._*`
- **the user's own names**, 200 at most, for all tasks

A name with a folder in it, one that no file can have, and one that would leave out nearly everything (`*`, `*.*`, `*e*`) are refused with the reason.
`FolderScanner` asks for the rules at the beginning of each scan, so both sides of a run use the same ones.
The list of names of a single task (M-TSK-1.F7) is still not used.

### When the list changes (C11)

A name that is left out is reported by the scan as left out. That is neither there nor deleted, and nothing is planned for it.

| | While the name is left out | When it comes off the list |
|---|---|---|
| **Backup** | the copy on the drive stays as it is, and so does the baseline | the backup goes on from what it knew: a file that changed is copied and the old version set aside; one that was deleted from the original meanwhile is removed as always, and set aside |
| **Keep the same** | both files stay; the next run forgets their baseline | they are matched anew: the same size is compared, different contents are a question, and a file on one side only is copied to the other |
| **Checkpoint** | new ones do not contain it; it is in those saved before | the next one contains it |
| **Comparing with a checkpoint** | "not known" | compared as always |
| **Putting files back** | works, whatever the user's list says | the same |
| **Check of a drive** | the copy that is there is checked; one that is missing is not damaged, because it may be deleted to make room | as always |

The baseline of two folders is forgotten because both sides may have changed without anyone looking. The older version could otherwise win over
a newer one, or a file that was deleted on one side could be deleted on the other. A file deleted on one side while its name was left out therefore comes back.

After a change of the list each task needs a full scan (`ChangeFinder`), because until then nobody noted what happened to these files.

## The copy on a drive (C4, C9)

`App` calls `SettingsCopies.Look` every 30 seconds. A drive whose copy is known to be right is not touched, so this wakes no disk.

- **What is in it**: name and identity of the computer, the time; days for new tasks and names to leave out; the tasks with their names,
  kinds, times, days and reminders; their folders with paths; the names and serial numbers of their drives.
- **What is not**: passwords and sign-ins, which BackSync does not have; lists of files, the baseline, the history, questions, checkpoints, and when something ran.
- **Whoever has the drive can read it**, like the backup beside it. The settings page says so.
- **Where**: only on drives with a backup of a task, not on network folders. A drive that is not a destination any more keeps its last copy.
- **When not**: when the drive is not recognised, or is being [unplugged](unplugging.md). It takes a `DriveJob` like every other work on a drive.
- **How**: into a `.backsync-part` file, flushed, then renamed. A failure is logged and tried again after an hour, after a change, or when the drive comes back. No run notices it.
- **One file for each computer.** No computer writes over the copy of another, whichever is newer. If the file with the own identity names
  another computer, the data of BackSync were taken to a second computer: this one gets a new identity and a file of its own. Two computers
  with copied data *and the same name* cannot be told apart. A computer that is renamed gets a second file too.

## Loading (C5, C6, C10 to C12)

1. "Load from a drive…" lists the copies on the connected drives, the newest first, with the computer and the date. Nothing is written.
2. The copy is read as untrusted input. All of it must make sense: at most 5 MB, known fields only once, numbers within bounds, every
   reference to a place or drive in it, no path with `..`, no control characters. One mistake, and none of it is used. A newer version is named as such.
3. `Plan` says which tasks are new, which are here already, and where their folders are. A folder on a drive or the computer is found only by its own
   marker, not by its address. An address on the network is not opened, because Windows would try to sign in to whatever it names.
4. The user can show each folder that was not found. It is checked like a folder in the setup. If it cannot be used, nothing is loaded.
5. "Load" stores the tasks, **paused**. One whose folders cannot work beside those of the tasks here is left out, with the reason.
   Folders that were not shown are away until they are found or shown by loading again.
6. The user continues each task. Two folders are then [matched](engine.md#first-match-r-syn-002), and a backup asks before it replaces or removes
   anything ([first run](engine.md#backup-r-bak-001)). With an empty original it would remove everything, so it asks, and the drive keeps its files.

A task that has run here is never changed. One that was loaded and still waits can get other folders by loading again.

**Two computers with the same tasks.** The ids of a loaded task and its links are derived from the two computers and the old id, so they are
always the same here and never those of the other computer.

| On the drive | With two computers |
|---|---|
| marker of the drive and of a folder | shared: both know the folder by it |
| checkpoints | each task handles the lists with its own id only. Those of the other computer are not deleted, nor listed at the task; "Look on a drive…" shows them |
| files set aside | a task deletes nothing before its first run here. After that, those of the other computer go when their own days are over |
| the backup folder itself | **BackSync cannot see that another computer still writes to it.** Each would remove what only the other has, and set it aside. The dialog advises against it, and the first run asks |

The days and the names to leave out are taken over only when there is no task here (C12). Otherwise the dialog lists the names that differ.

## The report (C13)

It is text, shown whole before it is saved to a file that the user chooses. It has the date; the versions of BackSync, Windows and .NET;
the settings, of the own names only their number; how many folders, drives and open questions there are; and for each task, by number,
its kind, times, days, the kinds of its folders, and its last run with the outcome and the counts. It has no names or paths. BackSync sends it nowhere.

`Licences/Licences.txt` lists what is shipped with the app, Microsoft.Data.Sqlite, SQLitePCLRaw, SQLite and the projection of the Windows SDK, and .NET, which
BackSync brings along; the notices of its parts are in the folder `licences` beside the [installed program](installing.md). A test compares it with `packages.lock.json`. The projection is not in that file; its terms are named by their address.
