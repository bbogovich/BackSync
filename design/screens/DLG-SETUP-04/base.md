---
id: DLG-SETUP-04
title: "Add a task: both folders contain files"
status: active
version: 0.1.0
rev: 0
maturity: draft
area: SETUP
order: 50
kind: dialog
over: [SCR-HOME-01]
serves: [F-MIR-2]
satisfies: [F-MIR-2.AC1, F-MIR-2.AC2, F-MIR-2.AC3, F-MIR-2.AC4]
w: 754
h: 666
hash: 27e758b645e4
pins: [definition@0.2.0]
---

E1: Result | the comparison | four lines: already the same, only on the first, only on the second, different; each line opens its list of files
E2: What to do with files that differ | — | "Keep the newer one", "Keep the one on Laptop", "Keep the one on NAS", "Keep both", "Let me decide one by one"
E3: Promise | — | "Nothing is deleted. Versions that are not kept can be brought back for 30 days."
E4: Files that differ | the comparison | name and both dates; a double click opens a version
S1: state comparing: → "Comparing 18,240 files…" with progress and Stop
S2: state nothing differs: → E2 and E4 are hidden
S3: state one by one: → "Next" is on; the files become questions on Home and are left alone until answered
I1: entry: after DLG-SETUP-02, when both folders contain files
I2: "Keep the newer one" shows the hint "Uses the dates shown; check a few first"
A1: the lists are tables with column headings
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "Add a task", id: "DLG-SETUP-04", device: .desktop, chrome: "windows", window: "dialog")

struct Count: View {
  var number: String
  var text: String
  var act: String
  var body: some View {
    HStack(spacing: 12) { Text(number).bold().frame(width: 70, alignment: .trailing); Text(text).frame(width: 260, alignment: .leading); Text(act).foregroundStyle(.secondary); Spacer(); HyperlinkButton("Show") }
      .frame(width: 672)
  }
}

Wizard(step: "Step 3 of 4 · Keep two folders the same", title: "Both folders already contain files") {
  VStack(alignment: .leading, spacing: 2) {
    Count(number: "17,902", text: "already the same", act: "nothing to do")
    Count(number: "214", text: "only on Laptop · Documents", act: "will be copied to the NAS")
    Count(number: "96", text: "only on NAS · Documents", act: "will be copied to the laptop")
    Count(number: "28", text: "different", act: "choose below")
  }
  .id("E1")
  ComboBox("What should happen to the 28 files that differ?", items: ["Let me decide one by one"], selection: "Let me decide one by one").frame(width: 672).id("E2")
  Table(columns: ["File", "Laptop", "NAS"], rows: [["Budget.xlsx", "12 Dec 2026, 09:14", "3 Nov 2026, 20:02"], ["Letters\\Insurance.docx", "8 Jan 2025, 17:30", "19 May 2025, 11:45"], ["Recipes.docx", "2 Feb 2024, 08:10", "2 Feb 2024, 19:26"]]).frame(width: 672).id("E4")
  InfoBar("Nothing is deleted", message: "Versions that are not kept can be brought back for 30 days.", severity: .informational, isClosable: false).frame(width: 672).id("E3")
}
<!-- file: prose.md -->
The most careful moment in the app. After this comparison BackSync knows what both folders agree on.
