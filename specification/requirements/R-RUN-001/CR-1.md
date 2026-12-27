---
id: R-RUN-001.CR-1
target: R-RUN-001
kind: revision
version: 0.4.23
date: 2026-12-26
issue: "#22"
summary: "as built (#22): runs start by themselves, the pause, the page of a task and the switch for the battery"
from: 389a6e69f941
to: 02f86debc2ae
---

## Clauses

@ C6 edit
~ BackSync MUST put off copies larger than 100 MB while the laptop runs on battery below 20%, unless this is switched off or the user started the [-run.-]{+run; the other files of the run are copied, and the link is run again when the laptop is plugged in, charged to 20% or the setting is switched off.+}

## Files

(none)
