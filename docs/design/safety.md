# Questions and warnings

## Use cases

### UC-SAFE-01 Choose between two versions { #uc-safe-01 }

| Screens | Flow |
|---|---|
| [SCR-HOME-02](home.md#scr-home-02), [SCR-HOME-01](home.md#scr-home-01), [DLG-SAFE-01](#dlg-safe-01) | [FL-SAFE-01](#fl-safe-01) |

**Serves.** [F-SAF-1](../definition/features/safety.md#f-saf-1-ask-when-both-versions-changed) · **Satisfies.** F-SAF-1.AC1, F-SAF-1.AC2, F-SAF-1.AC3, F-SAF-1.AC4

The dates are shown as information only. BackSync does not recommend the newer one, because clocks can be wrong.

**Goal.** The right version is on both sides.

**Preconditions.**

1. One file was changed on both sides since the last sync.

**Trigger.** A notification says "Budget.xlsx has two versions".

**Main success scenario.**

1. The user clicks it, and DLG-SAFE-01 shows both versions with place, date and size.
2. The user opens one or both to look.
3. The user chooses one version, or "Keep both".
4. BackSync puts the chosen version on both sides and sets the other aside.

**Alternatives and exceptions.**

- **3a** the user clicks "Decide later" → the file waits, and the question stays on Home
- **3b** the file was deleted on one side → the choices are "Keep the file" and "Delete it on both sides"
- **3c** a version changed again while the question was open → the new version is shown and the user chooses again

**Outcome.** Both sides hold the same version; the other can be brought back for at least 30 days.

### UC-SAFE-02 Be asked about a large change { #uc-safe-02 }

| Screens | Flow |
|---|---|
| [SCR-HOME-02](home.md#scr-home-02), [SCR-HOME-01](home.md#scr-home-01), [DLG-SAFE-02](#dlg-safe-02) | [FL-SAFE-02](#fl-safe-02) |

**Serves.** [F-SAF-2](../definition/features/safety.md#f-saf-2-stop-before-a-suspiciously-large-change) · **Satisfies.** F-SAF-2.AC1, F-SAF-2.AC2

Nothing on the other side changes until the question is answered.

**Goal.** An accident does not reach the backup.

**Preconditions.**

1. Many files disappeared or changed at once.

**Trigger.** A notification says "“Family photos”: 340 files would be removed from the backup. Nothing was changed yet."

**Main success scenario.**

1. DLG-SAFE-02 shows the numbers and examples.
2. The user recognises the change as intended and clicks "Remove 340 files from the backup".

**Alternatives and exceptions.**

- **2a** it was a mistake → the user clicks "Put them back" and the files return from the backup to the original
- X1 — some files cannot be put back → SCR-HOME-01 names how many and one of them, and the task keeps waiting for them
- **2b** the user is not sure → "Leave everything as it is" keeps the task waiting

**Outcome.** The change was made on purpose, or was undone.

## Flows

### FL-SAFE-02 An unusually large change { #fl-safe-02 }

Use case [UC-SAFE-02](#uc-safe-02) · screens [SCR-HOME-02](home.md#scr-home-02), [SCR-HOME-01](home.md#scr-home-01), [DLG-SAFE-02](#dlg-safe-02)

**Flow chart.**

```mermaid
flowchart TD
  N1(["Many files are gone or changed"])
  N2["Hold the run and notify"]
  N3[["The user decides"]]:::gate
  N4{"What should happen?"}
  N5(["The change is made on the other side"]):::done
  N6["Copy the files back"]
  N7(["The task keeps waiting"]):::done
  N8(["The task goes on"]):::done
  N1 --> N2
  N2 --> N3
  N3 --> N4
  N4 -- "go ahead" --> N5
  N4 -- "put them back" --> N6
  N4 -- "leave everything" --> N7
  N6 --> N8
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Nothing is changed before the answer.

### FL-SAFE-01 Two versions { #fl-safe-01 }

Use case [UC-SAFE-01](#uc-safe-01) · screens [SCR-HOME-02](home.md#scr-home-02), [SCR-HOME-01](home.md#scr-home-01), [DLG-SAFE-01](#dlg-safe-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["A file changed on both sides"])
  N2{"Are the contents the same?"}
  N3(["Nothing to ask"]):::done
  N4["Keep both as they are and notify"]
  N5[["The user decides"]]:::gate
  N6{"Which one?"}
  N7["Copy it to the other side and set the other version aside"]
  N8["Give one a second name and copy both"]
  N9(["The question stays on Home"]):::done
  N10(["Both sides are the same"]):::done
  N1 --> N2
  N2 -- "yes" --> N3
  N2 -- "no" --> N4
  N4 --> N5
  N5 --> N6
  N6 -- "one version" --> N7
  N6 -- "both" --> N8
  N6 -- "later" --> N9
  N7 --> N10
  N8 --> N10
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Until the decision, neither version is touched.

## Screens

### DLG-SAFE-01 Two versions of a file { #dlg-safe-01 }

**Kind:** dialog · **Use cases:** [UC-PLACE-03](places.md#uc-place-03), [UC-SAFE-01](#uc-safe-01) · **Status:** draft

**Purpose.**

No version is recommended. The dates are there to help, but a clock can be wrong.

The notification opens the dialog at its own file, if that is still waiting. The dialog looks at the files again every few
seconds while it is open.

<div class="mock" style="--w:754;--h:426" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Two versions of a file", id: "DLG-SAFE-01", device: .desktop, chrome: "windows", window: "dialog")

struct Version: View {
  var icon: String
  var place: String
  var date: String
  var size: String
  var tag: String
  var body: some View {
    VStack(alignment: .leading, spacing: 10) {
      HStack(spacing: 8) { Image(systemName: icon); Text(place).font(.headline) }
      Text("Changed " + date)
      Text("Size " + size)
      HStack { Button("Keep this one"); Button("Open"); Spacer() }
    }
    .padding(16).frame(width: 326).background(.cardBg).border(.separator).cornerRadius(6)
  }
}

VStack(alignment: .leading, spacing: 14) {
  HStack { Text("Budget.xlsx has two versions").font(.title2).bold(); Spacer() }.frame(width: 672).id("E1")
  Text("Plans").foregroundStyle(.secondary)
  HStack(spacing: 8) { Button("Previous file"); Text("1 of 3"); Button("Next file"); Spacer() }.frame(width: 672)
  Text("It is not the same in “Laptop” and in “NAS”. Which one is right?")
  HStack(spacing: 20) {
    Version(icon: "this.pc", place: "Laptop", date: "12/26/2026 8:12 AM", size: "48 KB", tag: "a").id("E2")
    Version(icon: "windows.network", place: "NAS", date: "12/25/2026 9:40 PM", size: "51 KB", tag: "b").id("E3")
  }
  .id("E4")
  Text("What you do not keep can be brought back for 30 days.").id("E8")
  HStack(spacing: 8) { CheckBox("Do the same for the other 2 files").id("E7"); Spacer(); Button("Decide later").id("E6"); Button("Keep both").id("E5") }.frame(width: 672)
}
.padding(24).frame(width: 720)
```

</div>

**States.**

- state deleted on one side: → the title is "Budget.xlsx was changed and deleted", that side says "Deleted" and the buttons read "Keep the file" and "Delete it on both sides"
- state changed again: a version changed while the dialog was open → its details are refreshed within seconds, with "This version has just changed.", and an answer to the old one is not taken
- state one side away: → "“NAS” is away. You can decide now; it is carried out when “NAS” is back.", and it has no "Open"

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| File | the question | name and folder; when several wait "1 of 3" between "Previous file" and "Next file" |
| First version | the first place | place, date, size and "Open"; a folder is called "Folder" and has no "Open" |
| Second version | the second place | the same |
| Keep this one | — | one button under each version, both alike |
| Keep both | — | the version from the second place gets a second name, "Budget (from NAS).xlsx"; only there when both are files |
| Decide later | — | closes the dialog; the question stays on Home |
| Do the same for all | — | only when other files of the same kind wait between the same two places; applies the next answer to all of them, except those that have changed |
| Kept versions | the task's kept files | a sentence under the versions says for how many days what is not kept can be brought back |

**Entry and exit.**

- entry: the notification, or the attention bar on SCR-HOME-01
- "Open" shows a read-only copy, so that looking cannot change the file; when it fails, a sentence says so
- after an answer the next file is shown; the dialog closes after the last one, also when the questions are withdrawn
- closing the window or Esc is "Decide later"

### DLG-SAFE-02 An unusually large change { #dlg-safe-02 }

**Kind:** dialog · **Use cases:** [UC-SAFE-02](#uc-safe-02) · **Status:** draft

**Purpose.** Also the place where a file-encrypting virus would show itself first.

<div class="mock" style="--w:754;--h:426" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "Family photos is waiting for you", id: "DLG-SAFE-02", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Did you mean to remove 340 files?").font(.title2).bold()
  InfoBar("340 of 500 files are gone from “C:\\Users\\Anna\\Family photos”.", message: "The backup “Home drive” still has them. BackSync has not changed it.", severity: .warning, isClosable: false).frame(width: 672).id("E1")
  Table(columns: ["Folder", "Files gone"], rows: [["2024", "212"], ["2025", "120"], ["Scans", "8"]]).frame(width: 672).id("E2")
  Text("If you go ahead, removed and replaced files are kept for 30 days in the hidden folder “.backsync\\removed” of the backup.").foregroundStyle(.secondary).frame(width: 672).id("E6")
  HStack(spacing: 8) {
    Button("Remove 340 files from the backup").id("E3")
    Spacer()
    Button("Put them back").id("E4")
    Button("Leave everything as it is").buttonStyle(.accent).id("E5")
  }
  .frame(width: 672)
}
.padding(24).frame(width: 720)
```

</div>

**States.**

- state many changed: files were changed, alone or besides others that are gone → "340 of 500 files were changed in “…”.", and "If you did not do this, do not go ahead and have the computer checked."; E3 reads "Replace 340 files in the backup"
- state original empty: → "“C:\Users\Anna\Family photos” is empty. BackSync has stopped to make sure this is intended."
- state gone and changed: both at once → E1 has both numbers, and E3 reads "Remove 300 and replace 40 files in the backup"
- state earlier changes: runs of the last hour had removed or replaced other files already → E6 says how many, that "Put them back" does not bring them back, and where they are

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| What happened | the held run | "340 of 500 files are gone from “C:\Users\Anna\Family photos”.", then that the backup still has them and was not changed |
| Examples | the held run | the folders concerned with their numbers, the most files first; the first five, then "Show all 13 folders"; files directly in the chosen folder are "Not in a folder" |
| Go ahead | — | "Remove 340 files from the backup" |
| Put them back | — | copies the files from the backup to where they are missing or changed |
| Leave everything as it is | — | default; the task keeps waiting |
| What else to know | the held run | that removed and replaced files are kept for the task's number of days and where, or that they are not kept and cannot be brought back; in S4 also what cannot be put back here |

**Entry and exit.**

- entry: the notification, or "See what changed…" on SCR-HOME-01
- after "Put them back" the task continues normally; when a file could not be put back, SCR-HOME-01 says so and the task keeps waiting
- E3 starts the run; when more has changed meanwhile, it can ask again
- an answer that is given during a run waits for its end
