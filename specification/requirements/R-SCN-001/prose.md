**Requirement.** A scan is a list of names, sizes and times. What it could not see it says so, and nothing is concluded from it.

**Rationale.** The most dangerous bug in a sync tool is to confuse "I could not look" with "it is gone". OneDrive placeholders look like files, but reading one downloads it.

A link and a file of OneDrive look alike in a listing: both are reparse points. Only the kind of the reparse point tells them apart, and Windows gives it without opening the file. Without that difference every file of a OneDrive folder would be skipped as a link.

A name that is left out is a third thing that must not be confused with "it is gone". A run of two folders that are kept the same therefore forgets what it knew about such files: otherwise a file that one side lost meanwhile would be removed from the other when the name comes back. A backup keeps what it knew, because its original always decides, and what it replaces is set aside.

Bringing files back does not follow the list of the user: what is on a drive can always be brought back.

**Verification.** Core tests on temporary folders, with listings that are changed on the way to stand for OneDrive and for a folder that cannot be read. What Windows itself reports is checked by hand (TC-M1).
