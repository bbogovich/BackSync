---
id: SCR-HIST-01
title: History
status: active
version: 0.1.0
rev: 0
maturity: draft
area: HIST
order: 140
kind: screen
serves: [F-HLT-2]
satisfies: [F-HLT-2.AC1, F-HLT-2.AC2]
w: 1034
h: 636
hash: 99b731fe05b2
pins: [definition@0.2.0]
---

E1: Search | — | finds runs and files by name
E2: Filter | — | all, or only problems; one task or all
E3: Entries | the runs of the last 90 days | time, task and one sentence; opening an entry lists its files
E4: Check result | the last check of a drive | "41,870 files read, all fine", or the list of damaged files with "Copy them again"
S1: state empty: → "Nothing has happened yet"
S2: state no match: → "No file with that name in the last 90 days"
I1: entry: "History"
I2: "Save as a file…" writes the shown entries as a text file, for someone who helps
A1: entries are a list with the time first
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-HIST-01", device: .desktop, chrome: "windows")

Shell(page: "History") {
  Text("History").font(.title2).bold()
  HStack(spacing: 10) {
    AutoSuggestBox("Search for a file").frame(width: 260).id("E1")
    ComboBox(items: ["All tasks"], selection: "All tasks").frame(width: 160)
    CheckBox("Only problems").id("E2")
    Spacer()
    Button("Save as a file…")
  }
  .frame(width: 742)
  Table(columns: ["When", "Task", "What happened"], rows: [["Today, 18:31", "Family photos", "Home drive updated: 412 copied, 1 removed, 2 skipped"], ["Today, 18:20", "Documents", "Caught up: 9 files to the NAS, 2 to the laptop"], ["Today, 18:19", "—", "The NAS can be reached again after 6 days"], ["19 December, 07:55", "Documents", "Budget.xlsx: you kept the laptop's version"], ["1 December, 20:15", "Family photos, monthly", "Checkpoint saved: 41,455 files, 3.1 GB new"]]).frame(width: 742).id("E3")
  InfoBar("Home drive was checked on 2 October", message: "41,102 files read, all fine.", severity: .success, isClosable: false).frame(width: 742).id("E4")
}
<!-- file: prose.md -->
Written in sentences, not in codes.
