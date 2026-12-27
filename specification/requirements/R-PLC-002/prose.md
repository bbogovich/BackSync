**Requirement.** The marker says who the drive is, and the serial number confirms it. If they disagree, or if there is only half the evidence, BackSync asks.

| Marker | Partition serial | Hardware serial | Result |
|---|---|---|---|
| matches | matches | any | recognised |
| missing | matches | matches | recognised, marker renewed |
| missing | matches | differs or not reported | ask |
| missing | differs | matches | ask |
| matches | differs | any | ask |
| on two drives at once | any | any | use neither, ask |
| missing | differs | differs or not reported | unknown, left alone |
| of a drive that is not known | one of the two matches | | ask |
| of a drive that is not known | differs | differs or not reported | unknown, left alone |
| cannot be read now | any | any | away, no question |

A missing hardware serial number is no obstacle: the marker and the partition serial number are enough. Without the
marker, such a drive is asked about. Some USB cases report one number for every drive in them; that number alone
never makes a drive recognised.

**Rationale.** Writing to the wrong drive is the worst mistake this app can make; a question once in a year is cheap.

**A replacement** starts without history, so the next run makes a complete copy. An original on the replaced drive is
away until its folder is chosen again: an empty folder must never be taken for the original.

**Places stored with a letter** come from versions that did not know drives. They are looked for by their own marker,
because the letter may belong to another drive by now.

**Verification.** A table-driven test covers every row; a manual test uses two real drives.

**A copy of a whole drive.** A sector-by-sector copy of a known drive carries its marker and partition serial number.
Connected together with the original it is one of two drives with the same driveId (C5). Connected alone it is
recognised as the original (C2), also when its case reports another hardware serial number.
