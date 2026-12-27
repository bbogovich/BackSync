# Getting files back

## Use cases

### UC-REST-01 Get files back from a checkpoint { #uc-rest-01 }

| Screens | Flow |
|---|---|
| [SCR-REST-01](#scr-rest-01) | [FL-REST-01](#fl-rest-01) |

**Serves.** [F-RST-1](../definition/features/restore.md#f-rst-1-get-files-back-from-a-checkpoint) · **Satisfies.** F-RST-1.AC1, F-RST-1.AC2, F-RST-1.AC3, F-RST-1.AC4

The list starts with what is missing, because that is why people come here.

**Goal.** A deleted or spoiled file is back.

**Preconditions.**

1. The drive with the checkpoint is connected.

**Trigger.** The user opens "Get files back".

**Main success scenario.**

1. On SCR-REST-01 the user picks the folder and the date.
2. The list shows files deleted since then and files changed since then.
3. The user ticks the files and can open the old version to look at it.
4. The user clicks "Put back 2 files".
5. BackSync puts them back and sets the present versions aside.

**Alternatives and exceptions.**

- **1a** the drive is away → a sentence under the date names it, because its checkpoints are not known without it
- **4a** the original folder is not reachable, or this is a new computer → only "Put them in another folder" is offered
- **4b** the folder is also kept the same as another one → a line says that the files will appear there too

**Outcome.** The files are back, and the versions they replaced are under "Recently removed".

### UC-REST-02 Bring back a recently removed file { #uc-rest-02 }

| Screens | Flow |
|---|---|
| [SCR-REST-01](#scr-rest-01) | [FL-REST-02](#fl-rest-02) |

**Serves.** [F-SAF-3](../definition/features/safety.md#f-saf-3-bring-back-recently-replaced-or-removed-files) · **Satisfies.** F-SAF-3.AC1, F-SAF-3.AC3

This covers mistakes of the last month without any checkpoint.

**Goal.** A deletion that was already copied is undone.

**Preconditions.**

1. It happened within the number of days for which the task keeps removed files, 30 unless changed.

**Trigger.** The user opens "Get files back" and chooses "Recently removed".

**Main success scenario.**

1. SCR-REST-01 lists files BackSync replaced or removed, newest first.
2. The user searches by name and ticks the file.
3. The user clicks "Put back 1 file".

**Alternatives and exceptions.**

- **1a** the file was kept on a drive that is away → it is not listed; the page says that only connected places are looked at

**Outcome.** The file is in its old folder and is copied to the other side as a new file.

## Flows

### FL-REST-02 Bringing back a recently removed file { #fl-rest-02 }

Use case [UC-REST-02](#uc-rest-02) · screens [SCR-REST-01](#scr-rest-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["A file is missing or was replaced"])
  N2["Open Recently removed and search"]
  N3["Tick the file and put it back"]
  N4(["The file is in its old folder"]):::done
  N1 --> N2
  N2 --> N3
  N3 --> N4
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Not built yet.

### FL-REST-01 Getting files back { #fl-rest-01 }

Use case [UC-REST-01](#uc-rest-01) · screens [SCR-REST-01](#scr-rest-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Something is missing or wrong"])
  N2{"Is it recent enough to be still kept?"}
  N3["Look under Recently removed"]
  N4["Pick a checkpoint from before it happened"]
  N5{"Is it there?"}
  N6["Look at the deleted and changed files"]
  N7["Tick the files and put them back"]
  N8(["Files are back; present versions are set aside"]):::done
  N1 --> N2
  N2 -- "yes" --> N3
  N2 -- "no, or not sure" --> N4
  N3 --> N5
  N4 --> N6
  N5 -- "yes" --> N7
  N5 -- "no" --> N4
  N6 --> N7
  N7 --> N8
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Both ways are on the same screen.

## Screens

### SCR-REST-01 Get files back { #scr-rest-01 }

**Kind:** screen · **Use cases:** [UC-REST-01](#uc-rest-01), [UC-REST-02](#uc-rest-02), [UC-SET-01](settings.md#uc-set-01) · **Status:** draft

**Purpose.**

Deleted files come first, because that is the usual reason to be here.

"Undo" sets the restored files aside again and puts the versions they replaced back. A file that was changed since then stays as
it is and is named.

A damaged file in a checkpoint is not put back: the present file stays, and the table says so.

A file that BackSync could not look for is never called deleted: it is "Not known", with the reason.

<div class="mock" style="--w:1034;--h:820" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-REST-01", device: .desktop, chrome: "windows")

VStack(alignment: .leading, spacing: 14) {
  Button("Back")
  Text("Get files back").font(.title2).bold()
  Text("See which files were deleted or changed since a checkpoint, open their old versions, or put them back.").frame(width: 742, alignment: .leading)
  Tabs(["From a checkpoint", "Recently removed"], selection: "From a checkpoint").id("E6")
  HStack(spacing: 16) {
    ComboBox("Folder", items: ["C:\\Users\\Anna\\Family photos"], selection: "C:\\Users\\Anna\\Family photos").frame(width: 320).id("E1")
    ComboBox("As it was on", items: ["1 December 2026, 20:15 · 1,204 files"], selection: "1 December 2026, 20:15 · 1,204 files").frame(width: 360).id("E2")
  }
  Text("Deleted: 6. Changed: 3. Compared with 1 December 2026.")
  Text("2 files could not be compared, so they may be deleted, changed or as they were. “All files” tells why.").frame(width: 742, alignment: .leading)
  VStack(alignment: .leading, spacing: 8) {
    Segmented(["Deleted (6)", "Changed (3)", "All files (1,204)"], selection: "Deleted (6)").frame(width: 400)
    AutoSuggestBox("Search by name").frame(width: 320)
  }
  .id("E3")
  Table(columns: ["", "File", "What happened", "Then", "Now"], rows: [["☑", "2026\\Lake\\IMG_2207.jpg", "Deleted", "14 Aug 2026, 11:02 · 4.1 MB", "—"], ["☑", "2026\\Lake\\IMG_2208.jpg", "Deleted", "14 Aug 2026, 11:03 · 3.9 MB", "—"], ["☐", "2026\\Lake\\IMG_2212.jpg", "Deleted", "14 Aug 2026, 11:09 · 4.4 MB", "—"], ["☐", "Lists\\Prints to order.docx", "Deleted", "2 Nov 2026, 16:40 · 28 KB", "—"]]).frame(width: 742).id("E4")
  HStack(spacing: 8) {
    Button("Open the old version")
    Button("Compare again")
  }
  Text("It opens as a copy that you can only read. The checkpoint stays as it is.")
  VStack(alignment: .leading, spacing: 8) {
    HStack(spacing: 8) {
      Button("Tick everything in “2026\\Lake”")
      Button("Tick all files in this list")
      Button("Remove all ticks")
    }
    Text("2 files are ticked.")
    Text("These files will also appear in the NAS.")
    HStack(spacing: 8) {
      Button("Put them in another folder…")
      Button("Put back 2 files").buttonStyle(.accent)
    }
  }
  .frame(width: 742).id("E5")
  Button("Look on a drive…")
  Text("For checkpoints and backups of another computer. BackSync only reads that drive.")
}
.padding(24)
```

</div>

**States.**

- state no checkpoint: → "No finished checkpoint is on a place that is connected.", what one is for, and "Save one now"; without a checkpoint task the button sets one up
- state comparing: → the list fills while comparing, a sentence says how many files are still to read, and old versions can be opened at once
- state nothing changed: → "Everything is as it was on 1 December 2026."; when some files could not be compared, it says instead that nothing was found but not everything could be compared
- state original away: → no file is called deleted or changed; a sentence says that BackSync does not know, and that old versions can be opened meanwhile; to put files back only "Put them in another folder…"
- state kept the same: the folder is kept the same as another → "These files will also appear in the NAS.", before and after putting back
- state done: → "2 files are back. The versions they replaced are under Recently removed.", with "Undo"; it stays until the next restore, also after the page was left; files that were not put back are in a table, each with the reason
- state not everything known: files could not be compared, or could not be copied when the checkpoint was saved → a sentence gives the number of each; the first are under "All files" with the reason, and never under "Deleted"
- state cut off: the drive is to be unplugged or goes away meanwhile, or the list of the checkpoint is missing or damaged → a sentence says which and what to do; what was not compared by then is not known
- state putting back: → how many files are done, and "Stop"; what is done stays, and nothing else can be put back meanwhile
- state from an unknown drive: → every file is listed as "Not known", a sentence says that there is nothing to compare with and, for a backup, that there is no list to check its files with; only "Put them in another folder…"
- state will be asked: so many files were replaced that a task will ask → a sentence names the task, and says that "Put them back" there would undo the restore

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Folder | checkpoint tasks, and "Look on a drive…" for a new computer | which folder to look in, by its path; "Look on a drive…" is a button under the page that asks for a drive or folder, and adds what it finds to this list and chooses it |
| Checkpoint | the saved checkpoints | date, time and number of files, with the place when there are several; the newest first and chosen; a place that is away is named in a sentence under the choice, because its checkpoints are not known without it |
| Filter | — | "Deleted", "Changed" and "All files", meaning since the checkpoint, each with its number, and "Deleted" chosen first; under it a search by any part of the name or path, without regard to case |
| Files | the checkpoint compared with now | a table with file, what happened, then and now, each with date and size; "What happened" is "Deleted", "Changed", "Unchanged", "Still being compared" or "Not known" with the reason; "Open the old version" under it opens the selected file as a copy that can only be read, and the checkpoint stays as it is; "Compare again" compares anew; each row has a tick, also set by the space bar |
| Put back | the ticked files | "Put back 2 files" to the old place, or "Put them in another folder…"; buttons tick the folder of the selected file, tick all in the list and remove all ticks; a sentence says that the present versions are kept |
| Recently removed | files set aside by all tasks | the same list for files BackSync replaced or removed, newest first, with place, what happened, date, size and the days left; a search, ticks and "Put back 1 file"; only places that are connected |

**Entry and exit.**

- entry: "Get files back" on SCR-HOME-01; or "Get files back" on SCR-TASK-01 with the checkpoint chosen
- "Tick everything in “Lake”" ticks everything in the folder of the selected file and below it, also what is not listed
