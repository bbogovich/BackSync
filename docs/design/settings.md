# Settings

## Use cases

### UC-SET-01 Move to a new computer { #uc-set-01 }

| Screens | Flow |
|---|---|
| [SCR-SET-01](#scr-set-01), [SCR-HOME-01](home.md#scr-home-01), [SCR-REST-01](restore.md#scr-rest-01) | — |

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

Only the switch for the battery (E4) is built. The others come with the settings of the app.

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
    SettingsCard("Go easy on battery", description: "Below 20%, large copies wait until the laptop is plugged in") { ToggleSwitch(isOn: true) }.id("E4")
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
| Go easy on battery | — | on to begin with: when the laptop runs on battery below 20%, files larger than 100 MB wait until it is plugged in, except in a run that the user started |
| Save the settings | — | a copy is kept on every backup drive; "Load settings from a drive…" is for a new computer |
| About | — | version, licences and "Save a report for someone who helps" |

**Entry and exit.**

- entry: "Settings" on SCR-HOME-01; Back returns there; changes apply at once, and one that cannot be saved is taken back with a sentence that says so
