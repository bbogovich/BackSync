**Context.** The request describes the app as an rsync wrapper for a system without rsync.

**Decision.** The copying itself is the small part. Two-way decisions, setting aside, plain reasons and restart need control of each file.

**Consequences.** Safety rests on the planner's tests and on the single file mover, `A-COPY-1`.
