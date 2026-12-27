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

- **1a** the drive is away → its checkpoints are listed in grey with "Connect Home drive to use these"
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

- **1a** the file was kept on a drive that is away → the row names the drive to connect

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

**Purpose.** Deleted files come first, because that is the usual reason to be here.

<div class="mock" style="--w:1034;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-REST-01", device: .desktop, chrome: "windows")

Shell(page: "Files") {
  Text("Get files back").font(.title2).bold()
  Tabs(["From a checkpoint", "Recently removed"], selection: "From a checkpoint").id("E6")
  HStack(spacing: 16) {
    ComboBox("Folder", items: ["Family photos"], selection: "Family photos").frame(width: 280).id("E1")
    ComboBox("As it was on", items: ["1 December 2026, 20:15"], selection: "1 December 2026, 20:15").frame(width: 300).id("E2")
  }
  HStack(spacing: 10) {
    Segmented(["Deleted (6)", "Changed (3)", "All files"], selection: "Deleted (6)").frame(width: 330)
    Spacer()
    AutoSuggestBox("Search by name").frame(width: 190)
  }
  .frame(width: 742).id("E3")
  Table(columns: ["", "File", "What happened", "Then", "Now"], rows: [["☑", "2026\\Lake\\IMG_2207.jpg", "Deleted", "14 Aug 2026 · 4.1 MB", "—"], ["☑", "2026\\Lake\\IMG_2208.jpg", "Deleted", "14 Aug 2026 · 3.9 MB", "—"], ["☐", "2026\\Lake\\IMG_2212.jpg", "Deleted", "14 Aug 2026 · 4.4 MB", "—"], ["☐", "Lists\\Prints to order.docx", "Deleted", "2 Nov 2026 · 28 KB", "—"]]).frame(width: 742).id("E4")
  HStack(spacing: 8) {
    Button("Open the old version")
    Spacer()
    Button("Put them in another folder…")
    Button("Put back 2 files").buttonStyle(.accent)
  }
  .frame(width: 742).id("E5")
}
```

</div>

**States.**

- state no checkpoint: → "No checkpoint yet", what one is for, and "Save one now"
- state comparing: → the list fills while comparing; ticking is possible at once
- state nothing changed: → "Everything is as it was on 1 December"
- state original away: → only "Put them in another folder…"
- state kept the same: the folder is kept the same as another → "These files will also appear on the NAS"
- state done: → "2 files are back. The versions they replaced are under Recently removed."

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Folder | checkpoint tasks, and "Look on a drive…" for a new computer | which folder to look in |
| Checkpoint | the saved checkpoints | date, number of files; those on drives that are away are grey and name the drive |
| Filter | — | "Deleted", "Changed" and "All files", meaning since the checkpoint, each with its number; and a search by name |
| Files | the checkpoint compared with now | tick, name, what happened, then and now; "Open" shows the old version without changing anything |
| Put back | the ticked files | "Put back 2 files" to the old place, or "Put them in another folder…" |
| Recently removed | files set aside by all tasks | the same list for files BackSync replaced or removed, newest first, with the days left |

**Entry and exit.**

- entry: "Get files back"; or "Get files back" on SCR-TASK-01 with the checkpoint chosen
- ticking a folder ticks everything in it
