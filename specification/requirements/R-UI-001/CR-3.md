---
id: R-UI-001.CR-3
target: R-UI-001
kind: correction
version: 0.4.21
date: 2026-12-26
issue: "#20"
summary: "as built (#20): the name of a drive is stored with Start"
from: f4a8bb65b370
to: 504b059e9bb6
---

## Clauses

@ C6 edit
~ Cancel, and a start that is refused or fails, MUST leave no task and no marker [-behind;-]{+behind. A name given to+} a drive [-that-]{+is+} [-the-]{+stored+} [-user-]{+with+} [-has-]{+"Start",+} [-named-]{+and+} stays [-known.-]{+when that start fails later.+}

## Files

(none)
