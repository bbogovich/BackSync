---
id: DLG-PLACE-01
title: What is this drive?
status: active
version: 0.1.0
rev: 0
maturity: draft
area: PLACE
order: 100
kind: dialog
over: [SCR-HOME-01]
serves: [F-PLC-2]
satisfies: [F-PLC-2.AC2, F-PLC-2.AC4]
w: 682
h: 636
hash: 0ddb13ed09af
pins: [definition@0.2.0]
---

E1: What Windows says | the drive | partition name, serial number, size, format and present letter
E2: Name | the partition name | the name used in BackSync
E3: This drive is kept somewhere else | — | sets a longer reminder time
E4: Question | why BackSync is unsure | "Home drive after a repair or a copy", "A new drive that replaces Home drive", "Something else, leave it alone"
S1: state new drive: → E2 and E3 are shown, E4 is hidden
S2: state unsure: the drive resembles a known one → E4 is shown and says what matches and what does not; nothing is copied until it is answered
S3: state two alike: two connected drives carry the same marker → asks for one to be unplugged
I1: entry: choosing an unknown drive during setup, "Add a drive" on SCR-PLACE-01, or an unsure match
I2: "Something else, leave it alone" is the default for S2
A1: the reason is read before the choices
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "What is this drive?", id: "DLG-PLACE-01", device: .desktop, chrome: "windows", window: "dialog")

VStack(alignment: .leading, spacing: 14) {
  Text("Is this Home drive?").font(.title2).bold()
  Text("It carries Home drive's mark, but its serial number is different. This happens after a drive was copied or formatted.").frame(width: 600, alignment: .leading)
  Panel(width: 600) {
    LabeledContent("Partition name", value: "BACKUP_A")
    LabeledContent("Serial number", value: "77B1-0C3E (Home drive had 5A2C-91F4)")
    LabeledContent("Size and format", value: "4 TB, NTFS")
    LabeledContent("Letter today", value: "F:")
  }
  .id("E1")
  VStack(alignment: .leading, spacing: 8) {
    RadioButton("It is Home drive after a repair or a copy")
    RadioButton("It is a new drive that replaces Home drive")
    RadioButton("Something else, leave it alone", checked: true)
  }
  .id("E4")
  TextBox("Name in BackSync", text: "Home drive").frame(width: 600).id("E2")
  CheckBox("This drive is kept somewhere else").id("E3")
  HStack { Spacer(); Button("Cancel"); Button("Continue").buttonStyle(.accent) }
}
.padding(24).frame(width: 648)
<!-- file: prose.md -->
Asked once for each new drive, and again only when something does not add up.
