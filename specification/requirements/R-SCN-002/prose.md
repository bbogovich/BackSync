**Requirement.** Notices give speed: a saved file is on its way after five quiet seconds. Full scans give certainty: they find what notices missed.

**Rationale.** Windows may drop notices when many arrive at once, and a NAS may not send any. The interval grows with the duration of a scan, so that an old NAS is busy with scans less than a tenth of the time.

A hint leads to an ordinary run, which scans both sides and decides from that. What BackSync writes itself is noticed too; it is recognised by comparing the file with what both sides last agreed on, so that a run does not cause the next one. A file that is written without a break, such as a log, would hold up all the others, so there is a limit to the wait.

**Verification.** Core tests with a fake clock and fake notices.
