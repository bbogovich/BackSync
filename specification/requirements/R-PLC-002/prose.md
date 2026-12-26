**Requirement.** The marker says who the drive is, and the serial number confirms it. If they disagree, or if there is only half the evidence, BackSync asks.

| Marker | Partition serial | Hardware serial | Result |
|---|---|---|---|
| matches | matches | any | recognised |
| missing | matches | matches | recognised, marker renewed |
| missing | matches | differs or not reported | ask |
| missing | differs | matches | ask |
| matches | differs | any | ask |
| on two drives at once | any | any | use neither, ask |
| missing | differs | differs | unknown, left alone |

**Rationale.** Writing to the wrong drive is the worst mistake this app can make; a question once in a year is cheap.

**Verification.** A table-driven test covers every row; a manual test uses two real drives.
