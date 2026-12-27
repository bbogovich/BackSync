**Requirement.** Due checkpoints wait for the drive and are not made up for one by one.

Whether one is due is worked out from the last runs and the clock each time BackSync looks: at the start, at least once an hour, when a place comes back, after each run, and when the task or a pause changes. So nothing has to be remembered while the drive is away, and a restart loses nothing.

A checkpoint that lacks files is a finished one (R-CHK-001.C7), so the next is due a whole period later. When the last one bears a date more than a day ahead, because the clock was wrong then, it does not count and one is saved now. The day of a monthly task can move to an earlier one for good: after 31 January comes 28 February, and after that 28 March.

The task is `automatic` with `repeat` set (M-TSK-1); without `repeat` it is on request. A task that was made before checkpoints could be repeated stays on request until the user changes it.

**Rationale.** Three checkpoints of the same day are worth no more than one.

Each try is a full copy, so a full drive or a loose cable must not start one after the other (C5). A failure needs somebody's help, so once a day is enough; one that was cut off, by the user as well, by the end of BackSync or by a drive that was pulled out, has a good chance the next time.

A checkpoint without its large files would count as finished, and no later run would add them. So a low battery never makes one that lacks files: it waits as a whole, or is finished once it has begun (C6).

**Verification.** Core tests with a fake clock, and tests of the store and the presentation. That a drive which comes back starts one has to be looked at on Windows.
