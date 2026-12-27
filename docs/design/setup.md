# Setting up a task

## Use cases

### UC-SETUP-01 Set up two folders to be the same { #uc-setup-01 }

| Screens | Flow |
|---|---|
| [SCR-HOME-01](home.md#scr-home-01), [DLG-SETUP-01](#dlg-setup-01), [DLG-SETUP-02](#dlg-setup-02), [DLG-SETUP-03](#dlg-setup-03), [DLG-SETUP-04](#dlg-setup-04), [DLG-SETUP-05](#dlg-setup-05) | [FL-SETUP-01](#fl-setup-01) |

**Serves.** [F-MIR-1](../definition/features/mirror.md#f-mir-1-keep-two-folders-the-same), [F-MIR-2](../definition/features/mirror.md#f-mir-2-match-two-folders-that-have-already-drifted-apart), [F-SET-1](../definition/features/setup.md#f-set-1-set-up-in-plain-language), [F-PLC-1](../definition/features/places.md#f-plc-1-choose-any-folder-as-a-place) · **Satisfies.** F-SET-1.AC3, F-MIR-2.AC2, F-MIR-2.AC3

The careful part is the comparison before the first copy. After that, the task needs no attention.

**Goal.** Two folders, on any two places, hold the same files from now on.

**Preconditions.**

1. Both folders can be reached now.

**Trigger.** The user clicks "Add a task" on SCR-HOME-01.

**Main success scenario.**

1. On DLG-SETUP-01 the user chooses "Keep two folders the same".
2. On DLG-SETUP-02 the user picks the first and the second folder.
3. BackSync compares the two folders and, when both contain files, shows the result on DLG-SETUP-04.
4. The user says what to do with files that differ.
5. On DLG-SETUP-03 the user keeps "Automatically".
6. The user reads the summary on DLG-SETUP-05 and clicks "Start".

**Alternatives and exceptions.**

- **2a** one folder is inside the other → the reason is shown and Next stays off
- **3a** one folder is empty → DLG-SETUP-04 is skipped
- **4a** not enough room → the missing amount is shown; the user picks another folder or frees space

**Outcome.** The folders are the same, the task is on Home, and every version that was not kept can be brought back for 30 days.

### UC-SETUP-02 Set up a backup to one or more drives { #uc-setup-02 }

| Screens | Flow |
|---|---|
| [SCR-HOME-01](home.md#scr-home-01), [DLG-SETUP-01](#dlg-setup-01), [DLG-SETUP-02](#dlg-setup-02), [DLG-PLACE-01](places.md#dlg-place-01), [DLG-SETUP-03](#dlg-setup-03), [DLG-SETUP-05](#dlg-setup-05) | [FL-SETUP-02](#fl-setup-02) |

**Serves.** [F-BAK-1](../definition/features/backup.md#f-bak-1-keep-a-backup-up-to-date), [F-BAK-2](../definition/features/backup.md#f-bak-2-back-up-to-more-than-one-drive), [F-SET-1](../definition/features/setup.md#f-set-1-set-up-in-plain-language), [F-PLC-2](../definition/features/places.md#f-plc-2-recognise-external-drives-whatever-their-letter) · **Satisfies.** F-BAK-1.AC3, F-BAK-2.AC3, F-SET-1.AC4

Backing up the NAS is the same task with a NAS folder as the original. Nothing is stored on the laptop in between.

**Goal.** A folder, on the laptop or on the NAS, always has a current copy on one or more drives.

**Preconditions.**

1. The original folder can be reached and the first drive is connected.

**Trigger.** The user clicks "Add a task" on SCR-HOME-01.

**Main success scenario.**

1. On DLG-SETUP-01 the user chooses "Keep a backup up to date".
2. On DLG-SETUP-02 the user picks the folder to protect.
3. The user picks the drive for the backup; a new drive is given a name on DLG-PLACE-01.
4. The user adds more drives with "Add another drive", or later from the task.
5. On DLG-SETUP-03 the user sets when it runs and after how many days to be reminded, for each drive.
6. The user reads the summary on DLG-SETUP-05 and clicks "Start".

**Alternatives and exceptions.**

- **3a** the drive cannot hold files as large as the largest one → a warning names the file and suggests another drive
- **3b** a second drive is not at hand → it is added later; the backup starts with the first

**Outcome.** The backup is running; each drive shows its own date.

### UC-SETUP-03 Save a checkpoint { #uc-setup-03 }

| Screens | Flow |
|---|---|
| [SCR-HOME-01](home.md#scr-home-01), [DLG-SETUP-01](#dlg-setup-01), [DLG-SETUP-02](#dlg-setup-02), [DLG-SETUP-03](#dlg-setup-03), [DLG-SETUP-05](#dlg-setup-05), [SCR-TASK-01](task.md#scr-task-01) | [FL-SETUP-03](#fl-setup-03) |

**Serves.** [F-CHK-1](../definition/features/checkpoints.md#f-chk-1-save-a-checkpoint) · **Satisfies.** F-CHK-1.AC3, F-CHK-1.AC4

The first checkpoint takes as long as copying the folder. So does each later one, because every checkpoint is complete by itself.

**Goal.** A complete dated copy exists that nothing will change.

**Preconditions.**

1. The drive is connected.

**Trigger.** The user clicks "Add a task", or "Save one now" on an existing checkpoint task.

**Main success scenario.**

1. On DLG-SETUP-01 the user chooses "Save a checkpoint".
2. On DLG-SETUP-02 the user picks the folder and the drive.
3. On DLG-SETUP-03 the user chooses "Only when I ask" or a reminder such as "Every month".
4. The user clicks "Start" on DLG-SETUP-05, and the first checkpoint is saved.

**Alternatives and exceptions.**

- **2a** the drive has too little room for one checkpoint → the missing amount is shown and Next stays off
- **4a** the drive is removed → the checkpoint is marked unfinished and is completed or removed next time

**Outcome.** The checkpoint is listed with its date, number of files and size.

## Flows

### FL-SETUP-02 Setting up a backup { #fl-setup-02 }

Use case [UC-SETUP-02](#uc-setup-02) · screens [SCR-HOME-01](home.md#scr-home-01), [DLG-SETUP-01](#dlg-setup-01), [DLG-SETUP-02](#dlg-setup-02), [DLG-PLACE-01](places.md#dlg-place-01), [DLG-SETUP-03](#dlg-setup-03), [DLG-SETUP-05](#dlg-setup-05)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Add a task"])
  N2["Choose a backup"]
  N3["Pick the folder and one or more places"]
  N4{"Is a drive new?"}
  N5["Name it"]
  N6["Choose when it runs"]
  N7["Read the summary and start"]
  N8(["The task is on Home"]):::done
  N1 --> N2
  N2 --> N3
  N3 --> N4
  N4 -- "yes" --> N5
  N4 -- "no" --> N6
  N5 --> N6
  N6 --> N7
  N7 --> N8
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** A drive can also be added later from the task.

### FL-SETUP-03 Saving a checkpoint { #fl-setup-03 }

Use case [UC-SETUP-03](#uc-setup-03) · screens [SCR-HOME-01](home.md#scr-home-01), [DLG-SETUP-01](#dlg-setup-01), [DLG-SETUP-02](#dlg-setup-02), [DLG-SETUP-03](#dlg-setup-03), [DLG-SETUP-05](#dlg-setup-05), [SCR-TASK-01](task.md#scr-task-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Add a task"])
  N2["Choose a checkpoint"]
  N3["Pick the folder and the drive"]
  N4["Choose when to repeat it"]
  N5["Read the summary and start"]
  N6(["The checkpoint is listed"]):::done
  N1 --> N2
  N2 --> N3
  N3 --> N4
  N4 --> N5
  N5 --> N6
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Not built yet.

### FL-SETUP-01 Which kind of task { #fl-setup-01 }

Use case [UC-SETUP-01](#uc-setup-01) · screens [SCR-HOME-01](home.md#scr-home-01), [DLG-SETUP-01](#dlg-setup-01), [DLG-SETUP-02](#dlg-setup-02), [DLG-SETUP-03](#dlg-setup-03), [DLG-SETUP-04](#dlg-setup-04), [DLG-SETUP-05](#dlg-setup-05)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Add a task"])
  N2{"What do you want to do?"}
  N3["Pick the first and the second folder"]
  N4["Pick the folder and one or more drives"]
  N5["Pick the folder and the drive"]
  N6["Compare both folders"]
  N7{"Do both contain files?"}
  N8["Choose when it runs"]
  N9["Say what to do with files that differ"]
  N10["Read the summary"]
  N11(["The task starts"]):::done
  N1 --> N2
  N2 -- "keep two folders the same" --> N3
  N2 -- "keep a backup up to date" --> N4
  N2 -- "save a checkpoint" --> N5
  N3 --> N6
  N4 --> N8
  N5 --> N8
  N6 --> N7
  N7 -- "yes" --> N9
  N7 -- "no" --> N8
  N8 --> N10
  N9 --> N8
  N10 --> N11
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Only keeping two folders the same needs the comparison step.

## Screens

### DLG-SETUP-01 Add a task: what do you want to do? { #dlg-setup-01 }

**Kind:** dialog · **Use cases:** [UC-SETUP-01](#uc-setup-01), [UC-SETUP-02](#uc-setup-02), [UC-SETUP-03](#uc-setup-03) · **Status:** draft

**Purpose.** The only question whose answer changes what happens to files.

<div class="mock" style="--w:754;--h:664" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-01", device: .desktop, chrome: "windows", window: "dialog")

struct Choice: View {
  var icon: String
  var title: String
  var text: String
  var on: Bool = false
  var body: some View {
    HStack(alignment: .top, spacing: 14) {
      Image(systemName: icon).font(.title2)
      VStack(alignment: .leading, spacing: 4) { Text(title).font(.headline); Text(text).foregroundStyle(.secondary) }
      Spacer()
      RadioButton("", checked: on)
    }
    .padding(16).frame(width: 672, alignment: .leading).background(.cardBg).border(on ? "#005fb8" : "#d6d6d6").cornerRadius(6)
  }
}

Wizard(step: "Step 1 of 4", title: "What do you want to do?", back: false) {
  Choice(icon: "arrow.triangle.2.circlepath", title: "Keep two folders the same", text: "Work in either folder. Changes and deletions are repeated in the other.").id("E1")
  Choice(icon: "arrow.right", title: "Keep a backup up to date", text: "A copy that always looks like the original. Files you delete are deleted from the copy too, and can be brought back for 30 days.", on: true).id("E2")
  Choice(icon: "camera", title: "Save a checkpoint", text: "A copy of today’s files that never changes. Use it to get old versions back later.").id("E3")
  Button("Help me choose").id("E4")
}
```

</div>

**States.**

- state initial: nothing chosen → Next is off

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Keep two folders the same | — | "Work in either folder. Changes and deletions are repeated in the other." |
| Keep a backup up to date | — | "A copy that always looks like the original. Files you delete are deleted from the copy too, and can be brought back for 30 days." |
| Save a checkpoint | — | "A copy of today's files that never changes. Use it to get old versions back later." |
| Help me choose | — | asks up to three short questions, each with two buttons for the answer, and ends by choosing one of the choices |

**Entry and exit.**

- entry: "Add a task" on SCR-HOME-01
- Next opens DLG-SETUP-02, in the same window like every step
- a purpose clicked on SCR-HOME-01.S1 → the setup begins at DLG-SETUP-02 with it chosen; "Back" leads here

### DLG-SETUP-02 Add a task: which folders? { #dlg-setup-02 }

**Kind:** dialog · **Use cases:** [UC-SETUP-01](#uc-setup-01), [UC-SETUP-02](#uc-setup-02), [UC-SETUP-03](#uc-setup-03) · **Status:** draft

**Purpose.**

The path is what the user types or chooses; the place is shown under it by its name.

The picture shows a second drive that has too little room (S1), so that E6 is there.

<div class="mock" style="--w:754;--h:570" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-02", device: .desktop, chrome: "windows", window: "dialog")

struct Pick: View {
  var label: String
  var path: String
  var place: String
  var more: String = ""
  var body: some View {
    VStack(alignment: .leading, spacing: 4) {
      Text(label).bold()
      HStack(spacing: 8) { TextBox("", text: path).frame(width: 570); Button("Choose…") }
      Text(place)
      if more != "" { Text(more) }
    }
    .frame(width: 672, alignment: .leading)
  }
}

Wizard(step: "Step 2 of 4 · Keep a backup up to date", title: "Which folders?") {
  Text("Choose a folder, or type its path, such as \\\\nas\\documents, and press Enter.")
  Pick(label: "The folder to protect", path: "\\\\nas\\Family photos", place: "On nas").id("E1")
  VStack(alignment: .leading, spacing: 4) {
    Pick(label: "Where the backup goes", path: "E:\\Family photos", place: "On Home drive", more: "If this folder is not there yet, BackSync makes it when you click Start.")
    Text("Needs 212 GB · 1.4 TB free").id("E4")
  }
  .id("E2")
  VStack(alignment: .leading, spacing: 4) {
    Pick(label: "Where the backup goes", path: "F:\\Family photos", place: "On Off-site drive")
    Text("Off-site drive has 40 GB free and 212 GB are needed, so 172 GB are missing. Make room there, or take another place.").bold().frame(width: 672, alignment: .leading)
  }
  Button("Add another drive").id("E3")
  Button("Check again").id("E6")
  VStack(alignment: .leading, spacing: 4) { Text("Name of the task").bold(); TextBox("", text: "Family photos").frame(width: 672) }.id("E5")
}
```

</div>

**States.**

- state does not fit: → the reason under the folder, with the free and the missing amount; Next is off
- state impossible: the folders are one or one is inside the other, a backup would share its destination with another task, tasks would lead in a circle, or the place is a whole drive or share with no folder to take instead (E2) → the reason, with the name of the other task; Next is off
- state large files: the place cannot hold files of 4 GB or more → names the largest file; Next is off
- state online-only files: OneDrive keeps files online only → "38 files are not on this computer and cannot be copied", with how to change that; Next stays on
- state looking: the folders are looked at after each change → "Looking at the folders…"; Next is off until it ends

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| From | — | "The folder to protect", or "First folder" when two folders are kept the same; a box for the path, typed or pasted and taken with Enter or on leaving it, with the place by its name under it; "Choose…" offers "This computer", each NAS of which a folder is in use and the connected drives by name, each opening the Windows folder picker there, and "Type a network path…", which goes to the box, for one such as `\\nas\documents` |
| To | — | "Where the backup goes", or "Second folder"; like E1; for a whole drive, a new folder with the task's name is taken, and a sentence says that it is made on "Start" |
| Add another drive | — | only for a backup; adds one more place, with "Remove this place" |
| Room needed | sizes of the folder and the place | "Needs 212 GB · 1.4 TB free", under each place |
| Name | the folder's name | how the task is called on Home |
| Check again | shown with a refusal | looks at all folders again, after the cause was put right |

**Entry and exit.**

- entry: Next on DLG-SETUP-01
- a drive that is not known yet has the button "Name this drive…", which opens DLG-PLACE-01; Next is off until it has a name
- Next, when both folders of a "same" task contain files → compares them here (DLG-SETUP-04.S1), then opens DLG-SETUP-04

### DLG-SETUP-03 Add a task: when? { #dlg-setup-03 }

**Kind:** dialog · **Use cases:** [UC-SETUP-01](#uc-setup-01), [UC-SETUP-02](#uc-setup-02), [UC-SETUP-03](#uc-setup-03) · **Status:** draft

**Purpose.**

The suggested answers suit most people; Next can be clicked at once.

The picture shows a backup. For a checkpoint the page has only the four choices of E2, in the same form as E1. "Only when I ask" comes first because each checkpoint is a full copy: a drive fills by itself only when the user chose that.

<div class="mock" style="--w:754;--h:510" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-03", device: .desktop, chrome: "windows", window: "dialog")

Wizard(step: "Step 3 of 4 · Keep a backup up to date", title: "When should it run?") {
  VStack(alignment: .leading, spacing: 8) {
    RadioButton("Automatically", checked: true)
    Text("Copies changes whenever the places are connected.").frame(width: 640, alignment: .leading)
    RadioButton("Only when I ask")
    Text("Copies changes when you click Update now.")
  }
  .id("E1")
  Divider()
  Text("Remind me when a place has not been updated for").bold()
  VStack(alignment: .leading, spacing: 10) {
    HStack(spacing: 12) { Text("“Family photos” on Home drive"); Spacer(); ComboBox(items: ["7 days"], selection: "7 days").frame(width: 140) }.frame(width: 672)
    HStack(spacing: 12) { Text("“Family photos” on Off-site drive"); Spacer(); ComboBox(items: ["45 days"], selection: "45 days").frame(width: 140) }.frame(width: 672)
  }
  .id("E3")
  Divider()
  VStack(alignment: .leading, spacing: 8) {
    Text("Keep removed and replaced files for").bold()
    ComboBox(items: ["30 days"], selection: "30 days").frame(width: 200)
  }
  .id("E4")
}
```

</div>

**States.**

- state checkpoint: → E1, E3 and E4 are replaced by E2

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Automatically or Only when I ask | — | "Automatically" copies changes whenever the places are connected; with "Only when I ask" nothing starts by itself, the first run included |
| Repeat | — | only for a checkpoint: "Only when I ask", which is chosen to start with, "Every week", "Every month" and "Every 3 months"; each says when a checkpoint is saved |
| Remind me | — | per place: 7, 14, 30, 45 or 90 days without an update; 7 to start with, 45 when "This drive is kept somewhere else" was ticked in DLG-PLACE-01 |
| Keep removed files for | — | 7, 30 or 90 days, or "Do not keep them", which shows a warning; 30 to start with; not for a checkpoint |

**Entry and exit.**

- entry: Next on DLG-SETUP-02, or on DLG-SETUP-04
- Next opens DLG-SETUP-05

### DLG-SETUP-04 Add a task: both folders contain files { #dlg-setup-04 }

**Kind:** dialog · **Use cases:** [UC-SETUP-01](#uc-setup-01) · **Status:** draft

**Purpose.** The most careful moment in the app. After this comparison BackSync knows what both folders agree on.

<div class="mock" style="--w:754;--h:666" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-04", device: .desktop, chrome: "windows", window: "dialog")

struct Count: View {
  var text: String
  var body: some View {
    HStack(spacing: 10) { Image(systemName: "chevron.right"); Text(text); Spacer() }.frame(width: 672)
  }
}

Wizard(step: "Step 3 of 4 · Keep two folders the same", title: "Both folders already contain files") {
  VStack(alignment: .leading, spacing: 8) {
    Count(text: "17,902 already the same: nothing to do")
    Count(text: "214 only on Laptop: will be copied to NAS")
    Count(text: "96 only on NAS: will be copied to Laptop")
    Count(text: "28 different: choose below")
  }
  .id("E1")
  Table(columns: ["File", "Laptop", "NAS"], rows: [["Budget.xlsx", "12 Dec 2026, 09:14", "3 Nov 2026, 20:02"], ["Letters\\Insurance.docx", "8 Jan 2025, 17:30", "19 May 2025, 11:45"], ["Recipes.docx", "2 Feb 2024, 08:10", "2 Feb 2024, 19:26"]]).frame(width: 672).id("E4")
  Text("Click a date to open that version.")
  VStack(alignment: .leading, spacing: 8) {
    Text("What should happen to the files that differ?").bold()
    RadioButton("Keep the newer one")
    Text("Uses the dates shown; check a few first.")
    RadioButton("Keep the one on Laptop")
    RadioButton("Keep the one on NAS")
    RadioButton("Keep both")
    RadioButton("Let me decide one by one", checked: true)
  }
  .id("E2")
  Text("Nothing is deleted. Versions that are not kept can be brought back for 30 days.").id("E3")
}
```

</div>

**States.**

- state comparing: → on DLG-SETUP-02, "Comparing 18,240 files…" with progress and Stop, which stays there
- state nothing differs: → E2 and E4 are hidden
- state one by one: → "Next" is on; the files become questions on Home and are left alone until answered

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Result | the comparison | four lines: already the same, only on the first, only on the second, different; each line opens its list of files; a fifth line counts files that are left as they are because they cannot be read now |
| What to do with files that differ | — | "Keep the newer one", "Keep the one on …" once for each folder, named with its place, "Keep both", "Let me decide one by one"; none is chosen to start with, and Next is off until one is |
| Promise | the task's kept files | "Nothing is deleted. Versions that are not kept can be brought back for 30 days." during the setup, where DLG-SETUP-03 comes later; in a window of its own (I1) it names the task's number of days, but 30 at least, also when the task keeps nothing |
| Files that differ | the comparison | name and both dates; each date is a button that opens that version |

**Entry and exit.**

- entry: after DLG-SETUP-02, when both folders contain files; or "Choose…" on SCR-HOME-01.S11 for a task whose answer was not used, as after a restart: then in a window of its own with "Go ahead" and "Decide later"
- "Keep the newer one" shows the hint "Uses the dates shown; check a few first"

### DLG-SETUP-05 Add a task: summary { #dlg-setup-05 }

**Kind:** dialog · **Use cases:** [UC-SETUP-01](#uc-setup-01), [UC-SETUP-02](#uc-setup-02), [UC-SETUP-03](#uc-setup-03) · **Status:** draft

**Purpose.** If the summary sounds wrong, Back leads to the answer that caused it.

<div class="mock" style="--w:754;--h:466" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-05", device: .desktop, chrome: "windows", window: "dialog")

Wizard(step: "Step 4 of 4 · Keep a backup up to date", title: "Is this what you want?", next: "Start") {
  VStack(alignment: .leading, spacing: 8) {
    Text("What BackSync will do").bold()
    Text("Whenever something changes in “Family photos” on nas, BackSync copies it to “Family photos” on Home drive and “Family photos” on Off-site drive. A place that is not connected is brought up to date the next time it is.").frame(width: 640, alignment: .leading)
  }
  .id("E1")
  VStack(alignment: .leading, spacing: 8) {
    Text("Files you delete").bold()
    Text("They are removed from the backup too. You can bring them back for 30 days.").frame(width: 640, alignment: .leading)
  }
  .id("E2")
  VStack(alignment: .leading, spacing: 8) {
    Text("What BackSync will never do").bold()
    Text("BackSync will never change or delete anything in “Family photos” on nas.").frame(width: 640, alignment: .leading)
  }
  .id("E3")
  Text("First run: 41,870 files, 212 GB for each place.").id("E4")
}
```

</div>

**States.**

- state checkpoint: → "Each checkpoint needs the full 212 GB.", with "on each place" when there are several; E1 says that the first is saved now, when the others are (DLG-SETUP-03.E2) and that one which is due while a place is away is saved when the place is connected again, and E3 that no finished checkpoint is changed, or deleted by itself
- state not started: the task could not be set up although no folder is to blame → "BackSync could not set up “Family photos”. Try again.", and nothing was created

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| What BackSync will do | the answers given | two to four full sentences with the friendly names: what is copied where and when, for an automatic task that a place which is not connected is brought up to date the next time it is, and the answer of DLG-SETUP-04 |
| What happens to deleted files | the purpose | one sentence |
| What BackSync will never do | the purpose | one sentence that starts with "BackSync will never" |
| The first run | the comparison or the size | number of files and size; the time left is shown on SCR-HOME-01 once copying has begun |

**Entry and exit.**

- entry: Next on DLG-SETUP-03
- "Start" creates the task and starts it when it is automatic or a checkpoint, whose first one is saved at once; the dialog closes and the task appears on SCR-HOME-01
- "Start" that is refused, because something changed since the folders were looked at → back to DLG-SETUP-02 with the reason at the folder it concerns; nothing was created
