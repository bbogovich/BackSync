---
id: SCR-PLACE-01
title: Drives and places
status: active
version: 0.1.0
rev: 0
maturity: draft
area: PLACE
order: 90
kind: screen
serves: [F-PLC-1, F-PLC-2, F-PLC-3, F-HLT-2 (E4)]
satisfies: [F-PLC-2.AC3, F-PLC-3.AC4, F-PLC-3.AC2]
w: 1034
h: 636
hash: 44ee44056c4b
pins: [definition@0.2.0]
---

E1: Drive card | one per known drive | friendly name, partition name, serial number, size and free room, connected or away since when, and the tasks that use it
E2: NAS card | one per network place | friendly name, connected or away, and the tasks that use it
E3: Unplug | — | finishes the current file and releases the drive
E4: Check this drive | — | reads every backed-up file and compares it; can be stopped and continued
E5: Add a drive | connected drives that are not known | opens DLG-PLACE-01
S1: state away: → grey, "Away since 3 November"
S2: state locked: BitLocker → "Locked. Unlock it in Windows and BackSync carries on"
S3: state sign-in needed: the NAS refuses the sign-in → "The NAS did not accept the user name or password", with a button that opens the Windows sign-in
S4: state NAS refused by Windows: unsigned connections → explains that this NAS uses an older kind of connection that Windows blocks, with a link to the help page
I1: entry: "Drives and places"
I2: "Forget this drive…" says which tasks stop and that the files on the drive stay
A1: the serial number is read digit by digit
<!-- file: mockup.mockitdown -->
import WinUI
import "backsync/shell"
@Screen(title: "BackSync", id: "SCR-PLACE-01", device: .desktop, chrome: "windows")

Shell(page: "Drives") {
  HStack { Text("Drives and places").font(.title2).bold(); Spacer(); Button("Add a drive", icon: "plus").id("E5") }.frame(width: 742)
  Panel {
    HStack(spacing: 10) { Image(systemName: "local.disk"); Text("Home drive").font(.headline); Spacer(); Status(kind: "ok", text: "Connected · up to date today, 18:31") }
    Text("Partition \"BACKUP_A\" · serial number 5A2C-91F4 · 1.4 TB free of 2 TB").foregroundStyle(.secondary)
    Text("Used by: Family photos, Documents, Family photos monthly")
    HStack(spacing: 8) { Button("Unplug").id("E3"); Button("Check this drive").id("E4"); Text("Last checked 2 October").foregroundStyle(.secondary) }
  }
  .id("E1")
  Panel {
    HStack(spacing: 10) { Image(systemName: "local.disk"); Text("Off-site drive").font(.headline); Spacer(); Status(kind: "warn", text: "Away since 3 November · late") }
    Text("Partition \"BACKUP_B\" · serial number 18D0-77AE · kept somewhere else").foregroundStyle(.secondary)
    Text("Used by: Family photos, Documents")
  }
  Panel {
    HStack(spacing: 10) { Image(systemName: "windows.network"); Text("NAS").font(.headline); Spacer(); Status(kind: "ok", text: "Connected") }
    Text("Used by: Documents, Family photos").foregroundStyle(.secondary)
  }
  .id("E2")
}
<!-- file: prose.md -->
The partition name and serial number help a person match the card to the label on the drive.
