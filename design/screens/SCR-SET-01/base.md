---
id: SCR-SET-01
title: Settings
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SET
order: 150
kind: screen
serves: [F-RUN-1, F-SAF-3, F-PLC-1 (E3)]
satisfies: [F-RUN-1.AC1, F-SAF-3.AC3]
w: 1034
h: 636
hash: f86651a35fcc
pins: [definition@0.2.0]
---

E1: Start with Windows | — | on to begin with; switching it off says that backups then depend on starting BackSync
E2: Keep removed files for | — | the value suggested for new tasks, 30 days
E3: Files to leave out | — | "Temporary files and files that Windows and Mac make for themselves", on to begin with; and a list of own names such as "*.iso"
E4: Go easy on battery | — | on to begin with: when the laptop runs on battery below 20%, large copies wait
E5: Save the settings | — | a copy is kept on every backup drive; "Load settings from a drive…" is for a new computer
E6: About | — | version, licences and "Save a report for someone who helps"
S1: state settings loaded: → the tasks are listed and wait until their places are found
I1: entry: "Settings"; changes apply at once
A1: every switch has a name and a description
<!-- file: mockup.mockitdown -->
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
<!-- file: prose.md -->
Few settings, because the choices that matter belong to each task.
