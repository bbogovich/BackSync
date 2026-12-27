---
id: ST-1.CR-3
target: ST-1
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: 358783e8eb3b
to: e99096eda546
---

## Clauses

@ S1 edit
~ [-"The same" or -]"Up to date" (green, tick): the last complete check found nothing left to do, and the date is within the reminder time
@ S7 edit
~ "No backup {+yet", or "Not updated +}yet"{+ for two folders that are kept the same+} (amber, triangle): no run of the task has ever finished; one that finished with skipped files counts as finished

## Files

(none)
