**Requirement.** Notices give speed: a saved file is on its way after five quiet seconds. Full scans give certainty: they find what notices missed.

**Rationale.** Windows may drop notices when many arrive at once, and a NAS may not send any. The interval grows with the duration of a scan, so that an old NAS is busy with scans less than a tenth of the time.

**Verification.** Core tests with a fake clock and fake notices.
