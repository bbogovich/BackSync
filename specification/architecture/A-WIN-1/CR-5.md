---
id: A-WIN-1.CR-5
target: A-WIN-1
kind: revision
version: 0.4.34
date: 2026-12-27
issue: "#31"
summary: "as built (#31): BackSync installs, updates and removes itself for one user, and starts with Windows"
from: a56ae6b4e482
to: 235d07eded53
---

## Clauses

@ P6 insert after P5
+ provides: what Windows starts for this user at the sign-in, and whether the user has switched it off in Windows, which is only read
@ P7 insert after P6
+ provides: the entry in this user's list of installed apps, the link in the Start menu, whether a BackSync runs and the request that it ends, its start, and the deletion of its program files once it has ended

## Files

(none)
