# History and checks

## Use cases

### UC-HIST-01 Look something up and check a backup { #uc-hist-01 }

| Screens | Flow |
|---|---|
| [SCR-HIST-01](#scr-hist-01), [SCR-PLACE-01](places.md#scr-place-01) | [FL-HIST-01](#fl-hist-01) |

**Serves.** [F-HLT-2](../definition/features/health.md#f-hlt-2-see-what-happened-and-check-a-backup) · **Satisfies.** F-HLT-2.AC1, F-HLT-2.AC2

A check reads the whole drive and can take hours; it can be stopped and continued.

**Goal.** Find out what happened, or that a drive can be trusted.

**Preconditions.**

1. BackSync has been running.

**Trigger.** The user opens "History", or clicks "Check this drive" on SCR-PLACE-01.

**Main success scenario.**

1. On SCR-HIST-01 the user types part of a file name.
2. The entries for that file are listed with date, task and what was done.
3. For a check, BackSync reads every file on the drive and reports on SCR-HIST-01.

**Alternatives and exceptions.**

- **3a** files are damaged → they are listed, and "Copy them again" replaces them from the original

**Outcome.** The answer is on the screen.

## Screens

### SCR-HIST-01 History { #scr-hist-01 }

**Kind:** screen · **Use cases:** [UC-HIST-01](#uc-hist-01) · **Status:** draft

**Purpose.** Written in sentences, not in codes.

<div class="mock" style="--w:1034;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-HIST-01", device: .desktop, chrome: "windows")

Shell(page: "History") {
  Text("History").font(.title2).bold()
  HStack(spacing: 10) {
    AutoSuggestBox("Search for a file").frame(width: 260).id("E1")
    ComboBox(items: ["All tasks"], selection: "All tasks").frame(width: 160)
    CheckBox("Only problems").id("E2")
    Spacer()
    Button("Save as a file…")
  }
  .frame(width: 742)
  Table(columns: ["When", "Task", "What happened"], rows: [["Today, 18:31", "Family photos", "Home drive updated: 412 copied, 1 removed, 2 skipped"], ["Today, 18:20", "Documents", "Caught up: 9 files to the NAS, 2 to the laptop"], ["Today, 18:19", "—", "The NAS can be reached again after 6 days"], ["19 December, 07:55", "Documents", "Budget.xlsx: you kept the laptop's version"], ["1 December, 20:15", "Family photos, monthly", "Checkpoint saved: 41,455 files, 3.1 GB new"]]).frame(width: 742).id("E3")
  InfoBar("Home drive was checked on 2 October", message: "41,102 files read, all fine.", severity: .success, isClosable: false).frame(width: 742).id("E4")
}
```

</div>

**States.**

- state empty: → "Nothing has happened yet"
- state no match: → "No file with that name in the last 90 days"

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Search | — | finds runs and files by name |
| Filter | — | all, or only problems; one task or all |
| Entries | the runs of the last 90 days | time, task and one sentence; opening an entry lists its files |
| Check result | the last check of a drive | "41,870 files read, all fine", or the list of damaged files with "Copy them again" |

**Entry and exit.**

- entry: "History"
- "Save as a file…" writes the shown entries as a text file, for someone who helps

### FL-HIST-01 Looking something up { #fl-hist-01 }

Use case [UC-HIST-01](#uc-hist-01) · screens [SCR-HIST-01](#scr-hist-01), [SCR-PLACE-01](places.md#scr-place-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Something is to be found out"])
  N2{"A file, or a drive?"}
  N3["Search for the file"]
  N4["Check this drive"]
  N5(["The answer is on the screen"]):::done
  N1 --> N2
  N2 -- "a file" --> N3
  N2 -- "a drive" --> N4
  N3 --> N5
  N4 --> N5
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Not built yet.
