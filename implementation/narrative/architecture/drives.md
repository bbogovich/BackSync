# Drives

Realizes the part of A-PLACE-1 that knows external drives, in `src/BackSync.Core`, and the partitions of A-WIN-1 in
`src/BackSync.Windows`; implements R-PLC-002. When it looks is on [a page of its own](watching.md).

```mermaid
flowchart LR
  W[WindowsPartitions] -->|connected partitions| R[DriveRegistry]
  F[PlaceFolders] -->|marker of each| R
  S[(Store)] -->|known drives, what was left alone| R
  R --> D[DriveRecognition]
  D -->|recognised, unknown, left alone, unsure| R
  R -->|Find| P[PlaceRegistry]
  R -->|Questions| A[App] --> Q[DriveDialog]
  Q -->|Answer| R
```

| Symbol | What it does |
|---|---|
| `DriveRecognition.Recognise` | decides which connected partition is which known drive, from markers and serial numbers alone. It reads and writes nothing, so every case is a test |
| `DriveRegistry.Look` | asks for the connected partitions and recognises them; renews a missing marker (C3) and remembers the new partition name and letter, for people only |
| `DriveRegistry.Find` | the root of a known drive now, or null when it is away or not certain |
| `DriveRegistry.SetUp` | makes a drive known and marks it (C1, C16) |
| `DriveRegistry.Questions`, `Answer` | what only the user can tell, and carrying out what they said (C4 to C6, C9, C12 to C15) |
| `Marker` | writes and reads the markers of places and of drives |
| `WindowsPartitions.GetExternal` | the partitions of external drives, with their serial numbers |
| `StorageDescriptor.Read` | takes model, serial number and bus out of the bytes that Windows returns |
| `tools/BackSync.Drives` | lists what Windows reports for each letter, with the same code as the app |

## What a connected partition is

| Marker | Partition serial | Hardware serial | Result |
|---|---|---|---|
| matches | matches | any | recognised |
| matches | differs | any | ask |
| missing | matches | matches | recognised, marker renewed, unless another connected drive could be it too |
| missing | one of the two matches | | ask |
| missing, or of a drive that is not known | differs | differs or not reported | unknown |
| of a drive that is not known | one of the two matches | | ask |
| on two drives at once | any | any | use neither, ask for one to be unplugged |
| cannot be read now | any | any | away, no question |
| locked by BitLocker | cannot be read | matches one known drive | locked, no question (R-PLC-003.C5) |

**Known limit (R-PLC-002.C2):** a sector-by-sector copy of a drive has its marker and its partition serial number. Connected
without the original it is taken for the original, whatever hardware number it reports. Connected together with it, both are
refused (C5).

A USB case that reports no hardware serial number, or the same one for every drive, is therefore good enough while the
marker is there. The tests run three exFAT drives in all six orders of attachment, with and without hardware numbers.

## Which drives are external

A partition with a letter whose bus is USB, FireWire, SD or MMC, or that Windows calls a device that can be unplugged
while running. A drive that says nothing about itself counts when Windows calls it removable. The partition Windows runs
from never counts. Nothing of this needs administrator rights: the device is opened without any access.

## Decisions in the code

- **A question blocks only its drive.** `Find` returns null for it, so its places are away and no run starts (C8).
- **"Something else" is stored with the evidence**: the known drive, the marker and both serial numbers. When any of them
  changes, BackSync asks again (C12). The user can still set such a drive up as a new one by choosing a folder on it.
- **The known drive cannot be named twice.** While it is connected and recognised, another drive cannot be answered to be
  it or its replacement (C15).
- **A replacement gets a complete copy.** The folders of the backups are made and marked on it first; then one
  transaction moves the places and forgets the baselines, runs and last success; the drive's marker comes last. If that is
  cut off, the serial numbers lead to a question about the new drive. An original on the old drive is away until it is
  chosen again (C13).
- **A marker that is not known is kept** when a drive is set up, because another BackSync may have written it.
- **A drive that cannot be marked** is accepted only as an original and only with a hardware serial number (C16).
