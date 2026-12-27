---
id: R-HLT-002.CR-1
target: R-HLT-002
kind: revision
version: 0.4.30
date: 2026-12-27
issue: "#27"
summary: "as built (#27): the history, its entries, the names it keeps and what is never deleted"
from: ce79a3563241
to: 7ced18ad58fd
---

## Clauses

@ meta.constrained_by
- [A-HLT-1, M-RUN-1, M-RIT-1]
+ [A-HLT-1, M-HIS-1, M-RIT-1, M-RUN-1]
@ meta.design
- [SCR-HIST-01.E1, SCR-HIST-01.E2, SCR-HIST-01.E3, SCR-HIST-01.I2, SCR-HIST-01.S2]
+ [SCR-HIST-01.E1, SCR-HIST-01.E2, SCR-HIST-01.E3, SCR-HIST-01.E5, SCR-HIST-01.I2, SCR-HIST-01.S2]
@ C1 edit
~ A-HLT-1 MUST record each run with its numbers, and each file copied, replaced, removed, skipped or asked [-about.-]{+about; of a checkpoint only the files that were left out, because it has its own list of the others.+}
@ C2 replace
- A-HLT-1 MUST record arrivals, departures and answers.
+ A-HLT-1 MUST record arrivals and departures of drives and of computers on the network, answers, large changes that were put back, and files that the user got back, also when that was undone.
@ C3 replace
- A-HLT-1 MUST keep entries for 90 days and then delete them.
+ A-HLT-1 MUST keep entries for 90 days and then delete them, with the results of runs of that age; the last run and the last finished run of each link, and its last success, MUST stay whatever their age.
@ C5 edit
~ Entries MUST be shown as sentences in the words of the glossary; runs that found nothing to do MUST be left out of the [-list.-]{+list, also when they only left the same files as they are, for the same reasons, as the run listed before them.+}
@ C7 insert after C6
+ The files that an entry names MUST be those that were changed, also when a run was stopped or cut off; a run that was cut off is listed as stopped.
@ C8 insert after C7
+ A failure to write the history MUST NOT end a run.

## Files

```diff
--- a/TC-1.md
+++ b/TC-1.md
@@ -3,3 +3,3 @@
 title: One file's story
-verifies: [C1, C2, C5]
+verifies: [C1, C2, C5, C7, C8, V1]
 ---
@@ -7 +7,3 @@
 Given a file that was copied, asked about, answered and removed, then a search lists the four events in order as sentences, and empty runs are not listed.
+Given a run that is stopped, breaks off or was cut off, then its entry names exactly the files that were changed.
+Given a history that cannot be written, then the run still copies every file.
--- a/TC-2.md
+++ b/TC-2.md
@@ -7,2 +7,3 @@
 Given entries of 100 days, then those older than 90 are gone.
+Given a task that last ran four years ago, then its last run and its last success are still known.
 Given 500,000 entries, then a search answers within 2 seconds.
--- a/prose.md
+++ b/prose.md
@@ -4,2 +4,11 @@
 
-**Verification.** Core tests, one of them for speed.
+**All names are kept.** There is no limit to the files of one entry. A run of 50,000 files adds about 4 MB, for 90 days.
+A file that is left as it is run after run is stored once for all of them.
+
+**Status is not history.** The status, the reminders and the dates of checkpoints follow from the last runs of a link. A task that has not run
+for years must still say so, so C3 never deletes these.
+
+**Limits.** After a power cut between the change of a file and the note of it, that one file can lack its note. A drive that leaves and comes back while
+BackSync is not running is not noticed.
+
+**Verification.** Core, store and presentation tests, one of them for speed.
```
