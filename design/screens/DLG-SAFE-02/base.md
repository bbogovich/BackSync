---
id: DLG-SAFE-02
title: An unusually large change
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SAFE
order: 130
kind: dialog
over: [SCR-HOME-01]
serves: [F-SAF-2]
satisfies: [F-SAF-2.AC1, F-SAF-2.AC2]
w: 754
h: 426
hash: ecc5271f9000
pins: [definition@0.2.0]
---

E1: What happened | the held run | "340 of 500 files are gone from Family photos on the laptop"
E2: Examples | the held run | the folders concerned with their numbers; "Show all"
E3: Go ahead | — | "Remove 340 files from the backup"
E4: Put them back | — | copies the files from the other side to where they are missing or changed
E5: Leave everything as it is | — | default; the task keeps waiting
S1: state many changed: files were replaced rather than removed → "340 files were changed at once. If you did not do this, do not go ahead and have the laptop checked."
S2: state original empty: → "Family photos is empty. BackSync has stopped to make sure this is intended."
I1: entry: the notification, or the attention bar on SCR-HOME-01
I2: after "Put them back" the task continues normally
A1: the default button is the one that changes nothing
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "Family photos is waiting for you", id: "DLG-SAFE-02", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Did you mean to remove 340 files?").font(.title2).bold()
  InfoBar("340 of 500 files are gone from Family photos on the laptop", message: "The backup on Home drive still has them. BackSync has not changed it.", severity: .warning, isClosable: false).frame(width: 672).id("E1")
  Table(columns: ["Folder", "Files gone"], rows: [["2024", "212"], ["2025", "120"], ["Scans", "8"]]).frame(width: 672).id("E2")
  HStack(spacing: 8) {
    Button("Remove 340 files from the backup").id("E3")
    Spacer()
    Button("Put them back").id("E4")
    Button("Leave everything as it is").buttonStyle(.accent).id("E5")
  }
  .frame(width: 672)
}
.padding(24).frame(width: 720)
<!-- file: prose.md -->
Also the place where a file-encrypting virus would show itself first.
