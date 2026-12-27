**Requirement.** Restoring is itself harmless: what it replaces is set aside, and the checkpoint is only read.

**Rationale.** People restore under stress and sometimes choose the wrong date.

**A damaged file is not put back**, not even under another name: C3 asks that it is named, and only leaving the present file
loses nothing. Another checkpoint may have it undamaged. The user can still copy the damaged one in File Explorer.

**Verification.** Core tests, and a manual test on a second computer.
