---
id: R-CPY-002.CR-1
target: R-CPY-002
kind: correction
version: 0.4.6
date: 2026-12-26
issue: "#6"
summary: "as built (#6): retry times, room for a run, the names and records of set-aside files, putting an earlier version back, and the states of Home for skipped files and too little room"
from: b0a94ee4ca30
to: 0cb1337792b0
---

## Clauses

@ C1 edit
~ A-COPY-1 MUST move each file it is about to replace or remove to `.backsync/removed/<date and time of the run>/<path>` of the same place, before it does [-so.-]{+so; the date and time are in UTC, written `yyyy-MM-dd HH-mm-ssZ`, with `-2`, `-3` and so on after them when the path is taken there.+}
@ C2 replace
- A-COPY-1 MUST store with each set-aside file the time, the task and the reason.
+ A-COPY-1 MUST store with each set-aside file the time, the task, the reason and the keepDays that applied, as one line of JSON in `<date and time of the run>.jsonl` beside the folder, before it moves the file.
@ C5 edit
~ When a drive lacks room, A-COPY-1 MUST NOT delete set-aside files before their time, and MUST offer this to the [-user.-]{+user when the oldest of them would make up for the missing room.+}
@ C6 edit
~ Bringing a file back MUST put it at its old path and set aside a present file of that [-name.-]{+name for at least 30 days, also with keepDays 0.+}
@ C7 insert after C6
+ When a new version does not get the real name, A-COPY-1 MUST put the earlier one back.
@ C8 insert after C7
+ A-COPY-1 MUST ignore a record whose path leads out of its folder, through a link, or to BackSync's own files.
@ C9 insert after C8
+ When the task is gone, or its keepDays is 0 now, the keepDays stored with a set-aside file MUST count for C3.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -3,3 +3,3 @@
 title: Replace, remove, bring back
-verifies: [C1, C2, C6]
+verifies: [C1, C2, C6, C7, C8]
 ---
@@ -7 +7,4 @@
 Given a replaced and a removed file, then both are listed with time, task and reason; when both are brought back, then the old contents are at their old paths and the version in between is set aside.
+Given keepDays 0, when a file is brought back, then the present one is still set aside.
+Given a rename that fails, then the earlier version is back at its path.
+Given a record with a path that leads out of its folder, then it is not listed.
--- a/TC-2.md
+++ b/TC-2.md
@@ -3,3 +3,3 @@
 title: Time and room
-verifies: [C3, C4, C5]
+verifies: [C3, C4, C5, C9]
 ---
@@ -8,2 +8,3 @@
 Given keepDays 0, then nothing is set aside.
-Given a full drive, then no set-aside file is deleted without the user's answer.
+Given a task that is gone or keeps nothing now, then its files are deleted after the days stored with them.
+Given a full drive, then no set-aside file is deleted without the user's answer, and an offer names the oldest files that suffice, or none when they do not.
--- a/prose.md
+++ b/prose.md
@@ -1,2 +1,6 @@
 **Requirement.** The set-aside files lie in the hidden folder of the place itself. Moving there takes no time and no extra room, because it is the same drive. The real folder still equals the other side exactly.
+
+The records lie on the same drive as the files, so they are still there when BackSync is installed anew. A line without a file means nothing: it is written first, and a power cut may come between the two. Others can write to the drive too, therefore C8. When the user changes keepDays, the new number counts for files already set aside; switching it to 0 does not delete them early (C9).
+
+The offer of C5 names how many files and how much, and says that it cannot be undone. It is not made when even all of them would not suffice.
 
```
