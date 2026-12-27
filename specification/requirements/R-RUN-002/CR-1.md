---
id: R-RUN-002.CR-1
target: R-RUN-002
kind: revision
version: 0.4.23
date: 2026-12-26
issue: "#22"
summary: "as built (#22): runs start by themselves, the pause, the page of a task and the switch for the battery"
from: 5835223aa866
to: b3e1115001a2
---

## Clauses

@ C1 edit
~ A-RUN-1 MUST start automatic links by itself, and links on request only when the user [-asks.-]{+asks; repeating the rest of a run for files that were in use (R-CPY-001.C4) counts as asked.+}
@ C3 edit
~ A-RUN-1 MUST NOT run two links at the same time that share a drive or a network place, [-and-]{+nor two of one task, nor two of which one writes a folder that the other uses; it+} MAY run others together.
@ C5 edit
~ A run started by the user MUST go before waiting automatic ones, without interrupting a run in [-progress.-]{+progress; when the user starts several tasks together, no automatic run comes between them.+}
@ C6 edit
~ [-"Pause"-]{+"Pause everything", and a pause of one task,+} MUST{+ each+} hold automatic starts until it is ended, also over a [-restart,-]{+restart; a run in progress is finished,+} and{+ runs the user starts go on. A-RUN-1+} MUST remind the user {+of "Pause everything" once, +}after 24 hours.
@ C9 insert after C8
+ A-RUN-1 MUST NOT answer or skip a question: a link whose first match waits for the user (R-BAK-001.C7, R-SYN-002) starts only by the answer or by the user, and a link held for a large change (R-SAF-002) runs again only when A-SCAN-1 finds it due, and is held again.
@ C10 insert after C9
+ A-RUN-1 MUST NOT start a run on a drive that is being released or was released to be unplugged (R-PLC-004), nor on a place that is away; the link is due again when the place is back.
@ C11 insert after C10
+ A-RUN-1 MUST wait 2 seconds after a link becomes due, so that places which arrive together are run in the order of C2, and 10 seconds after a run that could not start; such a run holds up no other.
@ C12 insert after C11
+ Removing a task MUST stop its run and remove what BackSync remembers of it, and MUST NOT change, move or remove a file of the user, a marker or a set-aside file on either side.

## Files

```diff
--- /dev/null
+++ b/TC-4.md
@@ -0,0 +1,11 @@
+---
+id: TC-4
+title: Questions hold for runs nobody started
+verifies: [C9]
+---
+
+Given a backup whose first match waits for an answer, when a day passes and its places come and go, then it does not run until the user answers or starts it.
+Given a backup held for a large change, then the finder's regular scans run it again, each run is held, and no file is removed.
+Given files removed a few at a time over several automatic runs of one hour, then the run in which they pass the limit is held; the same number spread over many hours is not.
+Given a file with two versions, then automatic runs leave both as they are and keep the one question.
+Tests: `AFirstMatchWaitsForTheUser`, `ALargeChangeStaysHeld`, `ASlowDeletionIsAddedUpOverAutomaticRuns`, `ADeletionOverManyHoursIsNotAskedAbout`, `AnOpenQuestionIsNotAnsweredByARun` in `SchedulerTests`.
--- /dev/null
+++ b/TC-5.md
@@ -0,0 +1,10 @@
+---
+id: TC-5
+title: What cannot run holds up nothing
+verifies: [C10, C11]
+---
+
+Given a drive that was released to be unplugged, then no automatic run starts on it until it has come back.
+Given a run that cannot start, then it is tried again after 10 seconds, and the other links run meanwhile.
+Given a "same" link and a backup whose places arrive a moment apart, then the "same" link runs first.
+Tests: `ADriveThatIsLetGoIsLeftAlone`, `ARunThatCannotStartHoldsUpNothing`, `ABackupWaitsForWhatIsKeptTheSame` in `SchedulerTests`.
--- /dev/null
+++ b/TC-6.md
@@ -0,0 +1,9 @@
+---
+id: TC-6
+title: Removing a task
+verifies: [C12]
+---
+
+Given a task that has run, when it is removed, then the files, the markers and the set-aside files on both sides are as before, nothing watches its folders and it never runs again.
+Given another task that is running on the same drive, then removing does not wait for it.
+Tests: `RemovingATaskLeavesTheFiles`, `RemovingATaskDoesNotWaitForAnotherOnTheSameDrive` in `SchedulerTests`.
--- a/prose.md
+++ b/prose.md
@@ -5 +5,5 @@
 **Verification.** Core tests with fake runs and a fake clock.
+
+A pause is a promise about what BackSync does by itself. It does not refuse what the user asks for, because a user who clicks "Update now" during a pause means it.
+
+The limits for large changes add up the runs of one hour (R-SAF-002), whoever started them. A deletion that is slower than that is carried out without a question; each file is still set aside for the days of the task (R-CPY-002).
```
