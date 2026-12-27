**Requirement.** The check reads what was written, all of it.

**Rationale.** A drive can lose data without any message. Comparing names and dates would not notice.

**Limit.** The files are read as any program reads them, so Windows can answer from its memory for files that were copied or read shortly before. Such a read does not show what is on the drive. The page says so.

**Verification.** Store tests on real files: a changed byte with the same date, a missing file, a drive that goes away, a stop and a restart, a run that needs the drive, and "Copy them again" with changed and damaged originals. Nothing was tried on Windows.
