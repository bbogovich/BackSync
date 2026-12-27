---
id: DLG-SETUP-04.CR-2
target: DLG-SETUP-04
kind: correction
version: 0.3.19
date: 2026-12-27
issue: "#35"
summary: "design audit: corrected to the app as built (#35)"
pins: [definition@0.4.2]
from: 91a0595828e5
to: 5808a9f15ecb
---

## Clauses

@ E2 edit
~ What to do with files that differ | — | "Keep the newer one", "Keep the one on [-Laptop",-]{+…"+} [-"Keep-]{+once+} [-the-]{+for+} [-one-]{+each+} [-on-]{+folder,+} [-NAS",-]{+named with its place,+} "Keep both", "Let me decide one by one"; none is chosen to start with, and Next is off until one is
@ E3 replace
- Promise | — | "Nothing is deleted. Versions that are not kept can be brought back for 30 days."
+ Promise | the task's kept files | "Nothing is deleted. Versions that are not kept can be brought back for 30 days." during the setup, where DLG-SETUP-03 comes later; in a window of its own (I1) it names the task's number of days, or says that they cannot be brought back when the task keeps nothing

## Files

(none)
