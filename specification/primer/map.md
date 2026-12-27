# BackSync Specification — item map (generated)

id | kind | status | version r# | page | title
---|---|---|---|---|---
A-CHK-1 | architecture | active | 0.2.0 r0 | ARCH.1 | Checkpoints and restore
A-COPY-1 | architecture | active | 0.3.0 r1 | ARCH.1 | File mover
A-CORE-1 | architecture | active | 0.4.24 r1 | ARCH.1 | Sync engine
A-HLT-1 | architecture | active | 0.4.31 r1 | ARCH.1 | Status and history
A-PLACE-1 | architecture | active | 0.4.11 r3 | ARCH.1 | Place registry
A-RUN-1 | architecture | active | 0.2.0 r0 | ARCH.1 | Scheduler
A-SCAN-1 | architecture | active | 0.2.0 r0 | ARCH.1 | Scanner and watcher
A-STORE-1 | architecture | active | 0.2.0 r0 | ARCH.1 | Local store
A-UI-1 | architecture | active | 0.2.0 r0 | ARCH.1 | Tray app and window
A-WIN-1 | architecture | active | 0.4.34 r5 | ARCH.1 | Windows layer
ADR-1 | decisions | active | 0.2.0 r0 | ARCH.3 | WPF on .NET 10
ADR-2 | decisions | active | 0.2.0 r0 | ARCH.3 | An own engine instead of wrapping Robocopy
ADR-3 | decisions | active | 0.2.0 r0 | ARCH.3 | Remember the last agreed state
ADR-4 | decisions | active | 0.2.0 r0 | ARCH.3 | Recognise a drive by marker and serial numbers
ADR-5 | decisions | active | 0.3.0 r1 | ARCH.3 | Checkpoints as complete ordinary folders
ADR-6 | decisions | active | 0.4.3 r1 | ARCH.3 | SQLite for the local store
ADR-7 | decisions | active | 0.2.0 r0 | ARCH.3 | A per-user app, not a Windows service
ADR-8 | decisions | active | 0.2.0 r0 | ARCH.3 | Hold large changes
ADR-9 | decisions | active | 0.4.34 r0 | ARCH.3 | The program installs itself from a folder
M-CHK-1 | model | active | 0.4.26 r2 | ARCH.2 | Checkpoint
M-DCK-1 | model | active | 0.4.31 r0 | ARCH.2 | Drive check
M-DMG-1 | model | active | 0.4.31 r0 | ARCH.2 | Damaged copy
M-DRV-1 | model | active | 0.4.10 r1 | ARCH.2 | Drive
M-FIL-1 | model | active | 0.4.29 r1 | ARCH.2 | Baseline entry
M-HIS-1 | model | active | 0.4.31 r1 | ARCH.2 | History entry
M-LNK-1 | model | active | 0.4.18 r2 | ARCH.2 | Link
M-PLC-1 | model | active | 0.4.4 r1 | ARCH.2 | Place
M-QUE-1 | model | active | 0.4.20 r3 | ARCH.2 | Question
M-RIT-1 | model | active | 0.4.30 r2 | ARCH.2 | File of an entry
M-RUN-1 | model | active | 0.4.30 r3 | ARCH.2 | Run
M-SET-1 | model | active | 0.4.33 r1 | ARCH.2 | Settings
M-TSK-1 | model | active | 0.4.33 r2 | ARCH.2 | Task
R-BAK-001 | requirements | active | 0.4.18 r2 | REQ.BAK | Planning a live backup
R-BAK-002 | requirements | active | 0.4.18 r2 | REQ.BAK | Several destinations
R-CHK-001 | requirements | active | 0.4.26 r2 | REQ.CHK | Saving a checkpoint
R-CHK-002 | requirements | active | 0.4.27 r2 | REQ.CHK | Repeating checkpoints
R-CPY-001 | requirements | active | 0.4.26 r2 | REQ.CPY | Copying a file safely
R-CPY-002 | requirements | active | 0.4.33 r5 | REQ.CPY | Setting files aside
R-CPY-003 | requirements | active | 0.4.14 r2 | REQ.CPY | Names, sizes and formats
R-DAT-001 | requirements | active | 0.4.33 r1 | REQ.DAT | What is stored, and where
R-HLT-001 | requirements | active | 0.4.27 r4 | REQ.HLT | Status and lateness
R-HLT-002 | requirements | active | 0.4.30 r1 | REQ.HLT | History
R-HLT-003 | requirements | active | 0.4.31 r2 | REQ.HLT | Checking a drive
R-PLC-001 | requirements | active | 0.4.4 r1 | REQ.PLC | Places and their markers
R-PLC-002 | requirements | active | 0.4.24 r3 | REQ.PLC | Recognising a drive
R-PLC-003 | requirements | active | 0.4.11 r1 | REQ.PLC | Noticing arrivals and departures
R-PLC-004 | requirements | active | 0.4.22 r2 | REQ.PLC | Unplugging safely
R-RST-001 | requirements | active | 0.4.28 r1 | REQ.RST | Showing what changed since a checkpoint
R-RST-002 | requirements | active | 0.4.29 r1 | REQ.RST | Putting files back
R-RUN-001 | requirements | active | 0.4.34 r4 | REQ.RUN | In the background
R-RUN-002 | requirements | active | 0.4.23 r1 | REQ.RUN | What runs and when
R-RUN-003 | requirements | active | 0.4.32 r1 | REQ.RUN | Show me first
R-RUN-004 | requirements | active | 0.4.34 r0 | REQ.RUN | Installing, updating and removing
R-SAF-001 | requirements | active | 0.4.25 r2 | REQ.SAF | Two versions of a file
R-SAF-002 | requirements | active | 0.4.24 r3 | REQ.SAF | Holding a large change
R-SAF-003 | requirements | active | 0.4.15 r1 | REQ.SAF | Folder pairs that cannot work
R-SCN-001 | requirements | active | 0.4.33 r2 | REQ.SCN | Listing a folder
R-SCN-002 | requirements | active | 0.4.22 r1 | REQ.SCN | When to look again
R-SYN-001 | requirements | active | 0.4.7 r1 | REQ.SYN | Planning a two-way sync
R-SYN-002 | requirements | active | 0.4.17 r1 | REQ.SYN | The first match
R-SYN-003 | requirements | active | 0.4.7 r1 | REQ.SYN | Carrying out a plan
R-UI-001 | requirements | active | 0.4.21 r3 | REQ.UI | Setting up a task
R-UI-002 | requirements | active | 0.4.16 r1 | REQ.UI | Words, messages and access
