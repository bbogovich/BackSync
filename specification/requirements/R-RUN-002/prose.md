**Requirement.** First agree, then back up, then freeze.

**Rationale.** If the backup ran first, it would hold files that change a minute later. Two runs on one drive would only slow each other.

**Verification.** Core tests with fake runs and a fake clock.

A pause is a promise about what BackSync does by itself. It does not refuse what the user asks for, because a user who clicks "Update now" during a pause means it.

The limits for large changes add up the runs of one hour (R-SAF-002), whoever started them. A deletion that is slower than that is carried out without a question; each file is still set aside for the days of the task (R-CPY-002).
