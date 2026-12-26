**Requirement.** A place is a folder with an identity of its own. BackSync puts a small hidden marker into it and later believes that it has found the folder only when the marker is there.

**Rationale.** An empty mount point, a different NAS at a hotel or a newly formatted drive can all answer under the old address. Without a marker they would look like a folder whose files were deleted.

A folder copied by hand in Explorer takes its marker along. Two folders would then claim to be the same place, so the copy is refused while the first is there. When the first is gone, the folder was moved, and the place follows it.

**Verification.** Core tests use made-up places; a manual test covers the real NAS.
