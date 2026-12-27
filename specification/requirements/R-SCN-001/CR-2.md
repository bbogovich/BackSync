---
id: R-SCN-001.CR-2
target: R-SCN-001
kind: revision
version: 0.4.33
date: 2026-12-27
issue: "#30"
summary: "as built (#30): files to leave out and what happens when the list changes, the copy of the settings on each backup drive, loading it on a new computer, about and report"
from: 4e1785785d81
to: ae7fa1623f1a
---

## Clauses

@ C3 edit
~ A-SCAN-1 MUST{+ always+} leave out `.backsync`, `.backsync-drive`, `BackSync Checkpoints`, {+`*.backsync-part`, `$RECYCLE.BIN` +}and [-names-]{+`System Volume Information`, and, unless the user has switched+} that [-match-]{+off,+} the [-common-]{+temporary+} [-patterns:-]{+and system files+} `~$*`, `*.tmp`, [-`*.backsync-part`, -]`Thumbs.db`, `desktop.ini`, [-`.DS_Store`,-]{+`.DS_Store`+} [-`._*`,-]{+and+} [-`$RECYCLE.BIN`, `System Volume Information`.-]{+`._*`.+}
@ C8 edit
~ A-SCAN-1 MUST compare names with the patterns of C3{+ and C10+} without regard to upper and lower case, for files and folders at every level, and MUST leave out a matching folder with everything in it.
@ C10 insert after C9
+ A-SCAN-1 MUST also leave out the names that the user has listed, in all tasks; `*` stands for any characters and `?` for one. A-UI-1 MUST refuse a name with a folder in it, one that no file can have, and one that would leave out nearly everything, and MUST say in words what a name means.
@ C11 insert after C10
+ When the names to leave out change, nothing MUST look deleted because of it. While a name is left out, the copies on a backup stay as they are, and a comparison MUST say "not known" for them. When it is not left out any more, a backup goes on from what it knew; two folders that are kept the same are compared anew, and the user is asked where their files differ.

## Files

```diff
--- /dev/null
+++ b/TC-5.md
@@ -0,0 +1,10 @@
+---
+id: TC-5
+title: The user's own names, and a list that changes
+verifies: [C3, C7, C10, C11]
+---
+
+Given "*.iso", then "a.ISO" and a folder "old.iso" with its files are left out at every level, and "a.iso.txt" is not.
+Given "*", "*.*", "*e*", "Videos/*.iso" and "a:b", then each is refused.
+Given a backup and a name that is left out from now on, then its copies stay, also when the original is deleted, and no large change is asked about.
+Given two folders that are kept the same and such a name, then a file deleted on one side meanwhile comes back from the other when the name is removed from the list, and files that differ are asked about.
--- a/prose.md
+++ b/prose.md
@@ -6,2 +6,6 @@
 
+A name that is left out is a third thing that must not be confused with "it is gone". A run of two folders that are kept the same therefore forgets what it knew about such files: otherwise a file that one side lost meanwhile would be removed from the other when the name comes back. A backup keeps what it knew, because its original always decides, and what it replaces is set aside.
+
+Bringing files back does not follow the list of the user: what is on a drive can always be brought back.
+
 **Verification.** Core tests on temporary folders, with listings that are changed on the way to stand for OneDrive and for a folder that cannot be read. What Windows itself reports is checked by hand (TC-M1).
```
