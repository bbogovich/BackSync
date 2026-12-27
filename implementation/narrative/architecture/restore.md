# Putting files back

How files come back from a checkpoint, from a drive that this computer does not know, and from what was set aside (A-CHK-1, R-RST-002,
SCR-REST-01). Nothing here was tried on Windows yet: [points 157 to 169](../open.md).

| Part | What it does |
|---|---|
| `FileRestorer` (`IFileRestorer`) | puts files back, undoes that, lists what was set aside, and looks on other drives |
| `FileRestorer.Session` | the work on one file after the other |
| `RestoreMarks` | makes a restored file a new change for each task with that folder |
| `RestoreActionViewModel` | the restore that is going on, its result and "Undo"; the app has one, which outlives the page |
| `RestoreViewModel.PutBack.cs`, `RemovedFilesViewModel` | the ticks, the buttons and "Recently removed" on the page |

## One file

1. Its path is checked. One that leads out of the folder or through a link, or a name that Windows does not allow, is not followed.
2. The file is copied to a part file beside its place, and its SHA-256 is compared with the list of the checkpoint.
3. What is at the place is looked at again, not taken from the comparison on the page.
4. The present file is set aside, for at least 30 days, whatever the task keeps.
5. The part file gets the name. The read-only mark is cleared on it, never on the checkpoint.

| Case | What happens |
|---|---|
| the copy differs from the list, or the list has no fingerprint for it | it is put nowhere; the present file stays, and the file is named as damaged |
| the present file has the same contents | nothing is written; it counts as "there already" |
| the present file is in use, only online, or cannot be set aside | it stays, and the file is named with the reason |
| the present file has changed since the comparison | the newer version is the one that is set aside |
| another folder was chosen | nothing is replaced: `Notes.txt` becomes `Notes 2.txt` |
| two ticked files differ only in upper and lower case | the reason is named, and none replaces the other |

The room is worked out before the first file. "Stop", a full disk or a drive that goes away ends the restore between two files, or leaves the
part file without a name. So each file is the old one or the new one, and the page says what was done.

Files are not put into the folder of the source, a folder `BackSync Checkpoints` or `.backsync`, or the destination of a backup.

## Beside the runs

A restore takes a turn in the [`Scheduler`](running.md) for its folders and holds a `DriveJob` for each drive, so no run works on the
same folders, and "Unplug" ends it.

## What the tasks make of it (C7)

The baseline of a task ([M-FIL-1](../../specification/architecture/model.md)) tells what the last run saw. Without more, a two-way sync would take a file that is
back for one that the other side has deleted, and remove it again.

| The restored file | Mark in the baseline | Next run |
|---|---|---|
| was deleted on both sides, or is still being deleted | `BroughtBack` is the side it was put on | it is new for the other side and is copied, without a question |
| replaces another version | the size of that side is -1 | it counts as changed, also with the size and time of the last run; a backup copies it too |

The marks are written before the file gets its name and taken back when it does not get it. An end between the two costs one needless
look at a file, and never a file.

**Many files.** A restore that replaces at least 20 files, and at least a quarter of the folder, makes a task [ask](engine.md#large-changes-r-saf-002) before it
carries them on. The question is not suppressed, because the task cannot know that the restore was meant. The page names the
task and says that "Put them back" there would undo the restore. Nothing is undone by itself.

## Undo (V1)

`RestoreResult` holds each file with its place, its SHA-256 and the version that was set aside. Undo goes through them backwards:

- A file that was changed since then stays, and is named.
- A file that the restore made is set aside, or deleted in another folder, where it is only a copy.
- A version that was replaced comes back.
- Folders that the restore made are removed when they are empty.

What could not be undone can be tried again. The tasks see an undo as a new change as well.

## Recently removed (C6)

`Removed` reads the set-aside files of all places that are connected and not being released, the newest first. The days left are those after which
`Expire` deletes the file: its own days, or the present days of the task. A file that a backup set aside goes back to the original of that
task, because a backup is not changed by hand; the one that was set aside stays.
Of two ticked versions of a file the newer one is put back last, and stays.

## A drive of another computer (C5)

"Look on a drive…" looks at the chosen folder, the folders above it and three levels below it, for lists of checkpoints and for the marker
of a backup. It follows no link and looks into 2,000 folders at most. **It only reads**: no marker, no entry in the store, and unfinished checkpoints stay.
There is nothing to compare with, so each file is "Not known" and goes into another folder. The tasks of the other computer are brought in with
["Load from a drive…"](settings.md#loading-c5-c6-c10-to-c12).

A live backup has no list. Its file is read twice: first for the SHA-256, then for the copy, which must match. This shows a drive that
reads badly, but not a file that was damaged before. The page says that there is no list.
An old version is opened as a checked copy in the folder `Opened`.
