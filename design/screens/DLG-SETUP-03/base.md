---
id: DLG-SETUP-03
title: "Add a task: when?"
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 40
kind: dialog
over: [SCR-HOME-01]
serves: [F-RUN-2, F-BAK-2 (E3), F-CHK-1 (E2), F-SAF-3 (E4)]
satisfies: [F-RUN-2.AC1, F-BAK-2.AC4, F-SAF-3.AC3]
w: 754
h: 510
hash: f08756abbb4a
pins: [definition@0.2.0]
---

E1: Automatically or Only when I ask | — | "Automatically" copies changes whenever the places are connected
E2: Repeat | — | only for a checkpoint: "Only when I ask", "Every week", "Every month", "Every 3 months"
E3: Remind me | — | per drive: 7, 14, 30, 45 or 90 days without an update; 7 to start with, 45 when "This drive is kept somewhere else" is ticked
E4: Keep removed files for | — | 7, 30 or 90 days, or "Do not keep them", which shows a warning; 30 to start with; not for a checkpoint
S1: state checkpoint: → E1, E3 and E4 are replaced by E2
I1: entry: Next on DLG-SETUP-02, or on DLG-SETUP-04
I2: Next opens DLG-SETUP-05
A1: each choice has its explanation as its description
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-03", device: .desktop, chrome: "windows", window: "dialog")

Wizard(step: "Step 3 of 4 · Keep a backup up to date", title: "When should it run?") {
  VStack(alignment: .leading, spacing: 8) {
    RadioButton("Automatically, whenever the places are connected", checked: true)
    RadioButton("Only when I ask")
  }
  .id("E1")
  Divider()
  Text("Remind me when a drive has not been updated for").bold()
  VStack(alignment: .leading, spacing: 10) {
    HStack(spacing: 12) { Image(systemName: "local.disk"); Text("Home drive").frame(width: 140, alignment: .leading); ComboBox(items: ["7 days"], selection: "7 days").frame(width: 120); CheckBox("This drive is kept somewhere else") }
    HStack(spacing: 12) { Image(systemName: "local.disk"); Text("Off-site drive").frame(width: 140, alignment: .leading); ComboBox(items: ["45 days"], selection: "45 days").frame(width: 120); CheckBox("This drive is kept somewhere else", checked: true) }
  }
  .id("E3")
  Divider()
  HStack(spacing: 12) {
    Text("Keep removed and replaced files for").bold()
    ComboBox(items: ["30 days"], selection: "30 days").frame(width: 120)
  }
  .id("E4")
}
<!-- file: prose.md -->
The suggested answers suit most people; Next can be clicked at once.
