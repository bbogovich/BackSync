---
id: DLG-SAFE-01
title: Two versions of a file
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SAFE
order: 120
kind: dialog
over: [SCR-HOME-01]
serves: [F-SAF-1]
satisfies: [F-SAF-1.AC1, F-SAF-1.AC2, F-SAF-1.AC3]
w: 754
h: 426
hash: 8e4f2515c65e
pins: [definition@0.2.0]
---

E1: File | the question | name and folder; "1 of 3" with arrows when several wait
E2: First version | the first place | place, date, size and "Open"
E3: Second version | the second place | the same
E4: Keep this one | — | one button under each version
E5: Keep both | — | the version from the second place gets a second name, "Budget (from NAS).xlsx"
E6: Decide later | — | closes the dialog; the question stays on Home
E7: Do the same for all | — | only when several files wait; applies the next answer to all of them
S1: state deleted on one side: → that side says "Deleted" and the buttons read "Keep the file" and "Delete it on both sides"
S2: state changed again: a version changed while the dialog was open → its details are refreshed, with "This version has just changed"
S3: state one side away: → "The NAS is away. You can decide now; it is carried out when the NAS is back."
I1: entry: the notification, or the attention bar on SCR-HOME-01
I2: "Open" shows a copy, so that looking cannot change the file
A1: neither version is chosen beforehand, and the focus starts on the file name
<!-- file: mockup.mockitdown -->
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
      LabeledContent("Changed", value: date)
      LabeledContent("Size", value: size)
      HStack { Button("Open"); Spacer(); Button("Keep this one").buttonStyle(.accent) }
    }
    .padding(16).frame(width: 326).background(.cardBg).border(.separator).cornerRadius(6)
  }
}

VStack(alignment: .leading, spacing: 14) {
  HStack { Text("Budget.xlsx has two versions").font(.title2).bold(); Spacer(); Text("1 of 3").foregroundStyle(.secondary) }.frame(width: 672).id("E1")
  Text("It was changed on the laptop and on the NAS since they were last the same. Which one is right?")
  HStack(spacing: 20) {
    Version(icon: "this.pc", place: "Laptop · Documents", date: "Today, 08:12", size: "48 KB", tag: "a").id("E2")
    Version(icon: "windows.network", place: "NAS · Documents", date: "Yesterday, 21:40", size: "51 KB", tag: "b").id("E3")
  }
  .id("E4")
  Text("The version you do not keep can be brought back for 30 days.").foregroundStyle(.secondary)
  HStack(spacing: 8) { CheckBox("Do the same for the other 2 files").id("E7"); Spacer(); Button("Decide later").id("E6"); Button("Keep both").id("E5") }.frame(width: 672)
}
.padding(24).frame(width: 720)
<!-- file: prose.md -->
No version is recommended. The dates are there to help, but a clock can be wrong.
