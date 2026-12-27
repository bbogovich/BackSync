---
id: R-CHK-002.CR-1
target: R-CHK-002
kind: revision
version: 0.4.27
date: 2026-12-27
issue: "#24"
summary: "as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder"
from: e8462b55d488
to: f9f9ca5d0f59
---

## Clauses

@ C4 edit
~ A-RUN-1 MUST save a checkpoint {+that is due by itself +}only after {+the +}waiting{+ and running+} "same" and backup runs that involve its original have ended.
@ C5 insert after C4
+ A-RUN-1 MUST count the time from the date that the last finished checkpoint bears, at the same local time of the day, in a shorter month on its last day; a checkpoint that failed MUST be tried again by itself a day later at the earliest, and one that was cut off or stopped an hour later at the earliest.
@ C6 insert after C5
+ While copies of more than 100 MB are put off to save power (R-RUN-001.C6), A-RUN-1 MUST put off a checkpoint that is due by itself and holds such a file as a whole, before anything of it is written, and start it when copies are no longer put off.
@ C7 insert after C6
+ A changed file MUST NOT start a checkpoint, and a pause of the task or of everything MUST hold back one that is due by itself.

## Files

```diff
--- /dev/null
+++ b/TC-2.md
@@ -0,0 +1,9 @@
+---
+id: TC-2
+title: The time that is counted, and a failure
+verifies: [C2, C5]
+---
+
+Given a weekly task whose last checkpoint bears 20:15 before the clocks change, then the next is due at 20:15 a week later; a time that the change leaves out moves an hour later.
+Given a last checkpoint that bears a date two days ahead, then one is due now.
+Given a checkpoint that failed, then nothing starts for a day, also after a restart and when the drive comes and goes; given one that was cut off, for an hour. A request saves one at once.
--- /dev/null
+++ b/TC-3.md
@@ -0,0 +1,9 @@
+---
+id: TC-3
+title: Low battery, a pause and changed files
+verifies: [C6, C7]
+---
+
+Given a battery below 20% and a file of more than 100 MB, when a checkpoint is due, then nothing is written and no run is stored; it is saved after the laptop is plugged in. With small files only it is saved at once, and a request never waits.
+Given a pause of the task or of everything, then nothing starts until it ends, and one checkpoint is saved then.
+Given a repeating task that is not due, when a file changes, then nothing starts.
--- a/prose.md
+++ b/prose.md
@@ -1,2 +1,8 @@
 **Requirement.** Due checkpoints wait for the drive and are not made up for one by one.
+
+Whether one is due is worked out from the last runs and the clock each time BackSync looks: at the start, at least once an hour, when a place comes back, after each run, and when the task or a pause changes. So nothing has to be remembered while the drive is away, and a restart loses nothing.
+
+A checkpoint that lacks files is a finished one (R-CHK-001.C7), so the next is due a whole period later. When the last one bears a date more than a day ahead, because the clock was wrong then, it does not count and one is saved now. Two checkpoints of a month can move to an earlier day: after 31 January comes 28 February, and after that 28 March.
+
+The task is `automatic` with `repeat` set (M-TSK-1); without `repeat` it is on request. A task that was made before checkpoints could be repeated stays on request until the user changes it.
 
@@ -4,2 +10,6 @@
 
-**Verification.** Core tests with a fake clock.
+Each try is a full copy, so a full drive or a loose cable must not start one after the other (C5). A failure needs somebody's help, so once a day is enough; one that was cut off, by the user as well, by the end of BackSync or by a drive that was pulled out, has a good chance the next time.
+
+A checkpoint without its large files would count as finished, and no later run would add them. So a low battery never makes one that lacks files: it waits as a whole, or is finished once it has begun (C6).
+
+**Verification.** Core tests with a fake clock, and tests of the store and the presentation. That a drive which comes back starts one has to be looked at on Windows.
```
