# A task and running it by hand

## Use cases

### UC-TASK-02 Change or remove a task { #uc-task-02 }

| Screens | Flow |
|---|---|
| [SCR-HOME-01](home.md#scr-home-01), [SCR-TASK-01](#scr-task-01), [DLG-PLACE-01](places.md#dlg-place-01) | [FL-TASK-02](#fl-task-02) |

**Serves.** [F-SET-1](../definition/features/setup.md#f-set-1-set-up-in-plain-language), [F-BAK-2](../definition/features/backup.md#f-bak-2-back-up-to-more-than-one-drive), [F-SAF-3](../definition/features/safety.md#f-saf-3-bring-back-recently-replaced-or-removed-files), [F-RUN-2](../definition/features/running.md#f-run-2-run-a-task-when-i-say-so)

Not possible: taking one drive out of a task; only the whole task can be removed.

**Goal.** A task does what the user wants now, or is no more.

**Preconditions.**

1. At least one task exists.

**Trigger.** The user opens the task on SCR-HOME-01.

**Main success scenario.**

1. On SCR-TASK-01 the user clicks "Change" or "Rename".
2. The user changes the name, when it runs, the reminder times or for how long removed files are kept.
3. The user clicks "Save", and the changes apply together.

**Alternatives and exceptions.**

- **1a** a backup is to go to one more drive → "Add another drive"; a drive that is not known yet is named on DLG-PLACE-01
- **1b** the task is no longer wanted → "Remove this task…", confirmed in the page; the files on both sides stay
- **3a** the change cannot be saved → a sentence says that everything stays as it was

**Outcome.** The task runs as changed, or is gone from SCR-HOME-01 with no file of the user touched.

### UC-TASK-01 Run a task by hand { #uc-task-01 }

| Screens | Flow |
|---|---|
| [SCR-HOME-01](home.md#scr-home-01), [SCR-TASK-01](#scr-task-01), [DLG-TASK-01](#dlg-task-01) | [FL-TASK-01](#fl-task-01) |

**Serves.** [F-RUN-2](../definition/features/running.md#f-run-2-run-a-task-when-i-say-so) · **Satisfies.** F-RUN-2.AC1, F-RUN-2.AC2, F-RUN-2.AC3

"Show me first" only looks; it never changes a file.

**Goal.** A task runs now, and its effect is known beforehand.

**Preconditions.**

1. The task's places are connected.

**Trigger.** The user opens the task on SCR-HOME-01.

**Main success scenario.**

1. On SCR-TASK-01 the user clicks "Show me first".
2. DLG-TASK-01 lists what would be copied, replaced and removed.
3. The user clicks "Do this now".
4. SCR-TASK-01 shows the progress and then the new date.

**Alternatives and exceptions.**

- **2a** there is nothing to do → the dialog says that both sides already agree
- **4a** the user clicks "Stop" → what is copied already is kept, the unfinished copy is discarded, and the rest waits for the next run

**Outcome.** The task has run once and stays in its chosen mode.

## Screens

### SCR-TASK-01 A task { #scr-task-01 }

**Kind:** screen · **Use cases:** [UC-HOME-01](home.md#uc-home-01), [UC-HOME-02](home.md#uc-home-02), [UC-SETUP-03](setup.md#uc-setup-03), [UC-TASK-01](#uc-task-01), [UC-TASK-02](#uc-task-02) · **Status:** draft

**Purpose.**

Everything about one task, including the reasons why a file was not copied.

The picture shows a backup; the table E6 at its end is there only for a checkpoint task, which has no E5 when nothing was left out. A single drive cannot be taken out of a task; only the whole task can be removed.

<div class="mock" style="--w:1034;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-TASK-01", device: .desktop, chrome: "windows")

VStack(alignment: .leading, spacing: 14) {
  Button("Back")
  VStack(alignment: .leading, spacing: 4) {
    Text("Family photos").font(.title2).bold()
    Text("Keep a backup up to date · Automatically")
    Status(kind: "warn", text: "Up to date except 2 items · checked at 18:31")
  }
  .id("E1")
  HStack(spacing: 8) {
    Button("Update now").id("E3")
    Button("Show me first").id("E4")
    Button("Pause this task").id("E8")
    Button("Change").id("E7")
    Button("Rename")
    Button("Add another drive")
    Button("Remove this task…")
  }
  .frame(width: 742)
  VStack(alignment: .leading, spacing: 6) {
    Text("Folder").font(.headline)
    Text("\\\\nas\\Family photos")
    Text("Connected")
    Text("Backup on").font(.headline)
    Table(columns: ["Backup on", "State", "Last updated", "Remind after"], rows: [["E:\\Family photos", "Connected", "Today, 18:31", "7 days"], ["F:\\Family photos", "Away since 3 November", "3 November 2026, 20:02", "45 days"]]).frame(width: 742)
  }
  .id("E2")
  Text("Not copied").font(.headline)
  Table(columns: ["File", "Why", "What to do"], rows: [["2026/Album.psd", "It is open in another program.", "Close it; BackSync tries again by itself."], ["Scans/Old: list.txt", "Windows does not allow “:” in a name.", "Rename it."]]).frame(width: 742).id("E5")
  VStack(alignment: .leading, spacing: 6) {
    Text("Checkpoints").font(.headline)
    Table(columns: ["Saved", "Files", "Size", "Checkpoints on", ""], rows: [["1 December 2026, 20:15", "1,204 files", "2 GB", "E:\\", "Open   Get files back   Delete…"], ["1 November 2026, 20:15", "1,198 files, 2 items left out", "2 GB", "E:\\", "Open   Get files back   Delete…"]]).frame(width: 742)
  }
  .id("E6")
}
.padding(24)
```

</div>

**States.**

- state running: → progress and the file being copied
- state nothing skipped: → E5 is hidden
- state remove task: → asks in the page, with "Remove the task" and "Keep the task", and says that the files on both sides stay as they are; "Remove the task" stops its run first and returns to SCR-HOME-01
- state after a restart: the last run left files out before BackSync was started → instead of E5 a sentence says so, and that "Update now" shows which
- state kept files: fewer days, or "Do not keep them", are chosen in E7 → a warning says what is deleted earlier or no longer kept
- state add a drive: → the folder is chosen as in DLG-SETUP-02 and refused for the same reasons; nothing is written before "Add", and the page says that an automatic task begins to copy at once
- state not saved: a change could not be saved → a sentence says that everything stays as it was

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Title and status | the task | name; purpose and when it runs, as "Keep a backup up to date · Automatically"; status (ST-1) |
| Sides | the task's folders | under "Folder" the first folder with its state; then a table of the other folders, headed "Backup on", for two folders that are kept the same "Other folder", or for checkpoints "Checkpoints on", with "State", "Last updated" ("Today, 18:31", a date, or "Never") and "Remind after"; under it what a folder has to say, with its button, as on SCR-HOME-01.E2 |
| Update now, or "Save one now" for a checkpoint task | — | runs the task for everything that is connected, also while it is paused; while running it reads "Stop" |
| Show me first | — | opens DLG-TASK-01, also while the task is paused; a checkpoint task does not have it |
| Skipped files | the last run | a table "Not copied" with file, why and what to do, such as "It is open in another program."; which program is not known; a file that is left out for the same reason at several destinations is listed once |
| Checkpoints | the finished checkpoints of a checkpoint task on every place that is connected | a table, the newest first, with date, files, how many were left out, size and place; "Open" shows the folder in File Explorer; "Get files back" opens SCR-REST-01 with this checkpoint chosen; "Delete…"; without any it says "No finished checkpoint is on a place that is connected." |
| Change | — | "Change" opens a form in the page with name, when it runs, the reminder time of each folder and the kept files; "Save" applies them together and "Cancel" leaves them as they are; "Rename" opens the same form at the name; for a checkpoint task the form has the name and the choices of DLG-SETUP-03.E2, and a new time counts from the last checkpoint at once; "Add another drive", not for two folders that are kept the same, and "Remove this task…" are buttons of their own |
| Pause this task | — | holds back what this task does by itself until it is clicked again, "Continue"; separate from SCR-HOME-01.E6 |

**Entry and exit.**

- entry: a card on SCR-HOME-01; Back returns there
- "Delete…" on a checkpoint asks in the page, names its date and place and says that it cannot be brought back, with "Delete the checkpoint" and "Keep the checkpoint"; when the place is away, or other files were in the folder, a sentence says what is still there

### DLG-TASK-01 Show me first { #dlg-task-01 }

**Kind:** dialog · **Use cases:** [UC-TASK-01](#uc-task-01) · **Status:** draft

**Purpose.**

Only looks. It never counts as an answer: what the run has to ask, it asks after "Do this now".

Checkpoints have no such dialog, because a checkpoint only adds a copy.

<div class="mock" style="--w:754;--h:448" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "DLG-TASK-01", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Family photos: what would happen").font(.title2).bold()
  Text("Nothing has been changed yet").bold()
  Text("2 files will be copied (8 MB) · 1 replaced (2 MB) · 1 removed (4 MB) · 1 left as they are").id("E1")
  Text("The copies need at most 10 MB of room in “Home drive”.").foregroundStyle(.secondary)
  Text("“Do this now” looks at the folders again and goes by what is there then. Files that are in use then are left out.").frame(width: 672, alignment: .leading)
  Text("Show")
  ComboBox(items: ["Everything (5)"], selection: "Everything (5)").frame(width: 320)
  Table(columns: ["What", "File", "Where or why"], rows: [["Copy", "2026\\Christmas\\IMG_4410.jpg", "to “Home drive”"], ["Copy", "2026\\Christmas\\IMG_4411.jpg", "to “Home drive”"], ["Replace", "2026\\Best of.docx", "in “Home drive”"], ["Remove", "2026\\Blurred.jpg", "from “Home drive”"], ["Leave as it is", "2026\\Online.mov", "Its contents are not on this computer."]]).frame(width: 672).id("E2")
  Text("Replaced and removed files can be brought back for 30 days.").foregroundStyle(.secondary)
  HStack { Spacer(); Button("Close"); Button("Do this now").buttonStyle(.accent).id("E3") }
}
.padding(24).frame(width: 720)
```

</div>

**States.**

- state comparing: → progress and Stop; while something else uses a folder it says that it waits; after Stop it says that not everything is known, and there is no list to run from
- state nothing to do: → "Both sides already agree"; E3 is hidden; when files are left as they are and nothing else would happen, "Nothing would be changed." with the list, and E3 is hidden too
- state changed meanwhile: files changed while the dialog was open → the run follows the new state, and the history shows what was done; the dialog says before that "Do this now" looks again
- state asks first: the run would ask before it changes anything, about the first match or a large change → the question in one sentence, that nothing is changed before the answer, and the files concerned as "Ask about"; nothing is listed as if it would be done
- state not known: new files of the same size on both sides are read only by the run → they are listed as "Compare", and a sentence says that it asks when they are not equal
- state cannot be done: a folder is away, or the drive has too little room → which one, how much is missing, and what to do

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Counts | the comparison | "12 files will be copied (48 MB) · 3 replaced (2 MB) · 1 removed (4 MB)", then how many are asked about, compared and left as they are; a kind without files is not named; under it the room that the copies need at most; a task with several drives has this for each folder, under its name |
| List | the comparison | what would happen, file, and where, or why it is left as it is; "Show" filters it by what would happen, with the number of each; it includes the folders that are made or removed and the dates that are corrected |
| Do this now | — | runs the task as "Update now" does and closes the dialog; it answers no question |

**Entry and exit.**

- entry: "Show me first" on SCR-TASK-01
- Close changes nothing

### FL-TASK-01 Running a task by hand { #fl-task-01 }

Use case [UC-TASK-01](#uc-task-01) · screens [SCR-HOME-01](home.md#scr-home-01), [SCR-TASK-01](#scr-task-01), [DLG-TASK-01](#dlg-task-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Open a task"])
  N2["Show me first"]
  N3{"Is there something to do?"}
  N4["Do this now"]
  N5(["Both sides already agree"]):::done
  N6(["The task has run"]):::done
  N1 --> N2
  N2 --> N3
  N3 -- "yes" --> N4
  N3 -- "no" --> N5
  N4 --> N6
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** "Show me first" is not built yet; "Update now" runs the task without it.

### FL-TASK-02 Changing or removing a task { #fl-task-02 }

Use case [UC-TASK-02](#uc-task-02) · screens [SCR-HOME-01](home.md#scr-home-01), [SCR-TASK-01](#scr-task-01), [DLG-PLACE-01](places.md#dlg-place-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Open a task"])
  N2{"What is to change?"}
  N3["Change and save"]
  N4["Pick the folder on the drive and add"]
  N5["Confirm removing"]
  N6(["The task runs as changed"]):::done
  N7(["The task is gone and the files stay"]):::done
  N1 --> N2
  N2 -- "how it runs" --> N3
  N2 -- "one more drive" --> N4
  N2 -- "remove it" --> N5
  N3 --> N6
  N4 --> N6
  N5 --> N7
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Everything happens in the page of the task.
