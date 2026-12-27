# A task and running it by hand

## Use cases

### UC-TASK-01 Run a task by hand { #uc-task-01 }

| Screens | Flow |
|---|---|
| [SCR-HOME-01](home.md#scr-home-01), [SCR-TASK-01](#scr-task-01), [DLG-TASK-01](#dlg-task-01) | — |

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
- **4a** the user clicks "Stop" → the current file is finished and the rest waits for the next run

**Outcome.** The task has run once and stays in its chosen mode.

## Screens

### SCR-TASK-01 A task { #scr-task-01 }

**Kind:** screen · **Use cases:** [UC-HOME-01](home.md#uc-home-01), [UC-SETUP-03](setup.md#uc-setup-03), [UC-TASK-01](#uc-task-01) · **Status:** draft

**Purpose.**

Everything about one task, including the reasons why a file was not copied.

Not built yet: "Show me first" (E4), the checkpoints (E6, I2). A single drive cannot be taken out of a task.

<div class="mock" style="--w:1034;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-TASK-01", device: .desktop, chrome: "windows")

Shell(page: "Home") {
  HStack(spacing: 10) {
    Button(icon: "arrow.left").buttonStyle(.subtle)
    VStack(alignment: .leading, spacing: 2) { Text("Family photos").font(.title2).bold(); Text("Keep a backup up to date · Automatically").foregroundStyle(.secondary) }
    Spacer()
    Status(kind: "warn", text: "Up to date except 2 files")
  }
  .frame(width: 742).id("E1")
  HStack(spacing: 8) {
    Button("Update now").buttonStyle(.accent).id("E3")
    Button("Show me first").id("E4")
    Button("Pause this task").id("E8")
    Button("Change", icon: "pencil").id("E7")
    Button("Rename")
    Button("Add another drive")
    Button("Remove this task…")
  }
  .frame(width: 742)
  Panel {
    HStack(spacing: 8) { Image(systemName: "windows.network"); Text("NAS · Family photos").bold(); Text("the original").foregroundStyle(.secondary); Spacer(); Status(kind: "ok", text: "Connected") }
  }
  Table(columns: ["Backup on", "State", "Last updated", "Remind after"], rows: [["Home drive", "Connected", "Today, 18:31", "7 days"], ["Off-site drive", "Away", "3 November 2026", "45 days"]]).frame(width: 742).id("E2")
  Text("Not copied").font(.headline)
  Table(columns: ["File", "Why", "What to do"], rows: [["2026\\Album.psd", "It is open in another program", "Close it; BackSync tries again by itself"], ["Scans\\Old: list.txt", "Windows does not allow this name", "Rename it on the Mac without the colon"]]).frame(width: 742).id("E5")
}
```

</div>

**States.**

- state running: → progress and the file being copied
- state nothing skipped: → E5 is hidden
- state remove task: → asks in the page, and says that the files on both sides stay as they are; "Remove the task" stops its run first
- state after a restart: the last run left files out before BackSync was started → instead of E5 a sentence says so, and that "Update now" shows which
- state kept files: fewer days, or "Do not keep them", are chosen in E7 → a warning says what is deleted earlier or no longer kept
- state add a drive: → the folder is chosen as in DLG-SETUP-02 and refused for the same reasons; nothing is written before "Add", and the page says that an automatic task begins to copy at once
- state not saved: a change could not be saved → a sentence says that everything stays as it was

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Title and status | the task | name, purpose and when it runs, status (ST-1); Rename, which opens E7 at the name |
| Sides | the task's folders | the original with its state, then each other folder with its state, last date and reminder time; under them what a folder has to say, with its button, as on SCR-HOME-01.E2 |
| Update now | — | runs the task for everything that is connected, also while it is paused; while running it reads "Stop" |
| Show me first | — | opens DLG-TASK-01; hidden until there is a preview |
| Skipped files | the last run | name, reason in words and what to do, "It is open in another program"; which program is not known |
| Checkpoints | a checkpoint task | date, files and size; "Open", "Get files back", "Delete…" |
| Change | — | name, when it runs, reminder time of each folder, kept files; "Save" applies them together. "Add another drive", not for two folders that are kept the same, and "Remove this task…" have buttons of their own |
| Pause this task | — | holds back what this task does by itself until it is clicked again, "Continue"; separate from SCR-HOME-01.E6 |

**Entry and exit.**

- entry: a card on SCR-HOME-01; Back returns there
- "Delete…" on a checkpoint names its date and says that it cannot be brought back

### DLG-TASK-01 Show me first { #dlg-task-01 }

**Kind:** dialog · **Use cases:** [UC-TASK-01](#uc-task-01) · **Status:** draft

**Purpose.** Only looks.

<div class="mock" style="--w:754;--h:448" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Family photos: what would happen", id: "DLG-TASK-01", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Nothing has been changed yet").font(.title2).bold()
  Text("12 files will be copied · 3 replaced · 1 removed").id("E1")
  Table(columns: ["What", "File", "Where"], rows: [["Copy", "2026\\Christmas\\IMG_4410.jpg", "to Home drive"], ["Copy", "2026\\Christmas\\IMG_4411.jpg", "to Home drive"], ["Replace", "2026\\Best of.docx", "on Home drive"], ["Remove", "2026\\Blurred.jpg", "from Home drive"]]).frame(width: 672).id("E2")
  Text("Replaced and removed files can be brought back for 30 days.").foregroundStyle(.secondary)
  HStack { Spacer(); Button("Close"); Button("Do this now").buttonStyle(.accent).id("E3") }
}
.padding(24).frame(width: 720)
```

</div>

**States.**

- state comparing: → progress and Stop
- state nothing to do: → "Both sides already agree"; E3 is hidden
- state changed meanwhile: files changed while the dialog was open → the run follows the new state, and the history shows what was done

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Counts | the comparison | "12 files will be copied · 3 replaced · 1 removed" |
| List | the comparison | what would happen, file, and where; can be filtered by what would happen |
| Do this now | — | runs the task and closes the dialog |

**Entry and exit.**

- entry: "Show me first" on SCR-TASK-01
- Close changes nothing
