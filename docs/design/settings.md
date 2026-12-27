# Settings

## Use cases

### UC-SET-01 Move to a new computer { #uc-set-01 }

| Screens | Flow |
|---|---|
| [SCR-SET-01](#scr-set-01), [SCR-HOME-01](home.md#scr-home-01), [SCR-REST-01](restore.md#scr-rest-01) | [FL-SET-01](#fl-set-01) |

**Serves.** [F-RST-1](../definition/features/restore.md#f-rst-1-get-files-back-from-a-checkpoint) · **Satisfies.** F-RST-1.AC4

The tasks start paused on purpose: an empty new laptop must never be taken for a folder whose files were deleted.

**Goal.** The files and the tasks are on a new laptop.

**Preconditions.**

1. A backup drive is connected and BackSync is installed.

**Trigger.** The user opens "Settings" and clicks "Load from a drive…".

**Main success scenario.**

1. On SCR-SET-01 the user picks the drive.
2. The tasks appear on SCR-HOME-01, paused, with a note for each folder that does not exist on this computer.
3. On SCR-REST-01 the user puts the files back, from a checkpoint or from the live backup.
4. The user clicks "Continue" on SCR-HOME-01.

**Alternatives and exceptions.**

- **2a** the folder has another path on this computer → the user picks the new one
- **4a** the folder is still empty → the large-change question protects the backup

**Outcome.** The new laptop has the files and carries on the tasks.

## Screens

### SCR-SET-01 Settings { #scr-set-01 }

**Kind:** screen · **Use cases:** [UC-SET-01](#uc-set-01) · **Status:** draft

**Purpose.**

Few settings, because the choices that matter belong to each task.

Only the check box for the battery (E4) is built: as built the page holds its title, that box and its sentence. The other rows of the picture come with the settings of the app.

<div class="mock" style="--w:1034;--h:636" markdown="1">

**Mockup.**

```mockitdown
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-SET-01", device: .desktop, chrome: "windows")

Shell(page: "Settings") {
  Text("Settings").font(.title2).bold()
  VStack(spacing: 6) {
    SettingsCard("Start with Windows", description: "Without this, nothing is copied until you start BackSync") { ToggleSwitch(isOn: true) }.id("E1")
    SettingsCard("Keep removed and replaced files for", description: "Used for new tasks") { ComboBox(items: ["30 days"], selection: "30 days") }.id("E2")
    SettingsCard("Leave out temporary and system files", description: "Files that Windows, Office and a Mac make for themselves") { ToggleSwitch(isOn: true) }.id("E3")
    SettingsCard("Go easy on battery", description: "While the battery is below 20 %, files larger than 100 MB wait until the computer is plugged in. Files that you update yourself are copied at once.") { CheckBox("Go easy on battery", checked: true) }.id("E4")
    SettingsCard("Settings from another computer", description: "A copy of the settings is on every backup drive") { Button("Load from a drive…") }.id("E5")
    SettingsCard("About BackSync", description: "Version, licences, a report for someone who helps") { Button("Open") }.id("E6")
  }
  .frame(width: 742)
}
```

</div>

**States.**

- state settings loaded: → the tasks are listed and wait until their places are found

**Elements.**

| Element | Content source | Behaviour |
|---|---|---|
| Start with Windows | — | on to begin with; switching it off says that backups then depend on starting BackSync |
| Keep removed files for | — | the value suggested for new tasks, 30 days |
| Files to leave out | — | "Temporary files and files that Windows and Mac make for themselves", on to begin with; and a list of own names such as "*.iso" |
| Go easy on battery | — | a check box, on to begin with, with the sentence "While the battery is below 20 %, files larger than 100 MB wait until the computer is plugged in. Files that you update yourself are copied at once." |
| Save the settings | — | a copy is kept on every backup drive; "Load settings from a drive…" is for a new computer |
| About | — | version, licences and "Save a report for someone who helps" |

**Entry and exit.**

- entry: "Settings" on SCR-HOME-01; Back returns there; changes apply at once, and one that cannot be saved is taken back with a sentence that says so

### FL-SET-01 Moving to a new computer { #fl-set-01 }

Use case [UC-SET-01](#uc-set-01) · screens [SCR-SET-01](#scr-set-01), [SCR-HOME-01](home.md#scr-home-01), [SCR-REST-01](restore.md#scr-rest-01)

**Flow chart.**

```mermaid
flowchart TD
  N1(["BackSync is installed on a new laptop"])
  N2["Load the settings from a backup drive"]
  N3["Put the files back"]
  N4["Continue"]
  N5(["The tasks carry on"]):::done
  N1 --> N2
  N2 --> N3
  N3 --> N4
  N4 --> N5
  classDef gate fill:#1d1d1f,color:#fff,stroke:#1d1d1f
  classDef agent fill:#fff3d6,stroke:#f0c46b,color:#7a4b00
  classDef done fill:#ddf3e4,stroke:#1a7f37,color:#1a7f37
```

**Sequence.** _To draw, if the task crosses the app boundary._

**Notes.** Not built yet. The tasks arrive paused.
