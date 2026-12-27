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
  Text("What BackSync did during the last 90 days, and what happened to each file. Older entries are deleted.").frame(width: 742, alignment: .leading)
  HStack(spacing: 10) {
    AutoSuggestBox("Search for a file").frame(width: 260).id("E1")
    ComboBox(items: ["All tasks"], selection: "All tasks").frame(width: 160)
    CheckBox("Only problems").id("E2")
  }
  .frame(width: 742)
  Table(columns: ["When", "Task", "What happened"], rows: [["Today, 18:31", "Family photos", "“Home drive” was updated: 412 copied, 1 removed, 2 skipped"], ["Today, 18:20", "Documents", "Caught up: 9 files to “NAS”, 2 to “Laptop”"], ["Today, 18:19", "—", "“NAS” can be reached again after 6 days"], ["19 December 2026, 07:55", "Documents", "“Budget.xlsx”: you kept the version in “Laptop”"], ["1 December 2026, 20:15", "Letters", "Checkpoint saved on “Blue drive”: 41,455 files"]]).frame(width: 742).id("E3")
  Text("“Home drive” was updated: 412 copied, 1 removed, 2 skipped").bold()
  Table(columns: ["Files of the chosen entry"], rows: [["“Lake\\IMG_2041.jpg” was copied to “Home drive”"], ["“Lake\\blurred.jpg” was removed from “Home drive”"]]).frame(width: 742).id("E5")
  Button("Save as a file…")
  Text("Writes the entries that are listed here as plain text, for someone who helps you. The text contains names of files and folders.").frame(width: 742, alignment: .leading)
  VStack(alignment: .leading, spacing: 8) {
    Text("Home drive was checked on 2 October 2026").bold()
    Text("41,102 files checked. 2 are damaged or missing.")
    Table(columns: ["File", "Where", "What is wrong"], rows: [["Lake\\IMG_2041.jpg", "Backup “Family photos”", "Its contents are not what was copied."], ["Letters\\Tax.docx", "Checkpoint of 1 September 2026, 20:15, “Letters”", "It is missing."]]).frame(width: 742)
    Text("Files of a checkpoint are not copied again: the originals may have changed since it was taken.").foregroundStyle(.secondary)
    Button("Copy them again")
    Text("Only files whose original is still the same as at the backup are copied. A damaged file is set aside first.").foregroundStyle(.secondary)
  }
  .id("E4")
}
```

</div>

**States.**

- state empty: → "Nothing has happened yet"
- state no match: → "No file with that name in the last 90 days"
- state filtered: no entry fits E2 → "Nothing here fits what you chose above."
- state too many: more than 5,000 files have the name → a sentence says that only the latest were looked at, and to type more of the name
- state unreadable: → a sentence says so, and to open the page again

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Search | — | "Search for a file" finds files by any part of their name or path, without regard to case, and runs by the name of their task, folder or drive; each file found is a row with what happened to it, so that the list reads as its story |
| Filter | — | "Only problems": what was skipped, stopped, failed or had to wait; and one task or all, also tasks that were removed, by their last name |
| Entries | what happened in the last 90 days | a table with "When", "Task" and "What happened", one sentence each, the newest first; a dash when no task is concerned; choosing a row lists its files (E5) |
| Check result | the latest check, and that of every other drive with damaged files | "41,870 files read, all fine", with how many could not be compared; or how many are damaged or missing and a table with "File", "Where" and "What is wrong", with "Copy them again" when a file of a backup is among them; files of a checkpoint are only named, and a sentence says why; afterwards how many were copied, and a table of those that were left, each with the reason; a check that is not complete says so and lists what it found so far |
| Files of the chosen entry | the row chosen in E3 | the sentence of the entry, and under it one sentence for each file, with the reason for one that was skipped; for a checkpoint only the files that were left out, and a sentence says that the checkpoint holds the others |

**Entry and exit.**

- entry: "History" on SCR-HOME-01, in the same window, with Back at the top; the page shows what had happened when it was opened
- "Save as a file…" asks for a place and writes the entries that are listed as plain text, each with its full date; a sentence says that the text contains names of files and folders; one that cannot be saved is told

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
