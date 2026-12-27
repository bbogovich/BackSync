---
id: R-RUN-001.CR-3
target: R-RUN-001
kind: revision
version: 0.4.27
date: 2026-12-27
issue: "#24"
summary: "as built (#24): checkpoints repeat every week, month or three months; pace after a failure, low battery, reminder"
from: e642a34f4eab
to: a6f4b5e8e4f1
---

## Clauses

@ C6 edit
~ BackSync MUST put off copies larger than 100 MB while the laptop runs on battery below 20%, unless this is switched off or the user started the run; the other files of the run are copied, {+except in a checkpoint, which is put off as a whole (R-CHK-002.C6), +}and the link is run again when the laptop is plugged in, charged to 20% or the setting is switched off.

## Files

(none)
