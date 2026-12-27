---
title: "Technical decisions"
spec_version: 0.4.34
status: draft
updated: 2026-12-27
page_id: ARCH.3
---

# Technical decisions

#### ADR-1 — WPF on .NET 10

**Context.** The request asks for a .NET app for Windows that lives beside the clock.

**Decision.** WPF, with the Fluent theme that .NET includes. Support dates are from the [.NET support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core) (checked 2026-12-25).

**Consequences.** No package is needed for the interface.

| | Statement |
|---|---|
| D1 | The app is a WPF application on .NET 10 (LTS), with the engine in a class library |
| O1 | rejected: WinUI 3 — it has no notification-area icon of its own and needs the Windows App SDK as a further dependency |
| O2 | rejected: .NET 11 — its support ends on the same day as that of .NET 10, 14 November 2028, so it offers no longer life |
| O3 | rejected: a web interface in a desktop shell — another runtime for an app that must stay small in the background |
| C1 | Windows Forms' NotifyIcon, part of the same SDK, provides the icon and its notifications |
| C2 | The engine and its tests also build and run on macOS and Linux |

---

#### ADR-2 — An own engine instead of wrapping Robocopy

**Context.** The request describes the app as an rsync wrapper for a system without rsync.

**Decision.** The copying itself is the small part. Two-way decisions, setting aside, plain reasons and restart need control of each file.

**Consequences.** Safety rests on the planner's tests and on the single file mover, `A-COPY-1`.

| | Statement |
|---|---|
| D1 | BackSync copies files with its own engine |
| O1 | rejected: calling Robocopy — it is one-way, cannot say why a file was skipped in a form the app can rely on, and removes files without setting them aside |
| O2 | rejected: bundling rsync — it needs a Unix layer on Windows, and is GPL |
| O3 | rejected: building on FreeFileSync — its licence terms and separate process do not fit, and its two-way database is not accessible *(licence not verified)* |
| C1 | The engine must be tested thoroughly, because it deletes files |

---

#### ADR-3 — Remember the last agreed state

**Context.** Three devices with three clocks change the same folders.

**Decision.** The approach of Unison and other two-way tools: state-based comparison with an archive of the last sync.

**Consequences.** The baseline is precious and is updated file by file.

| | Statement |
|---|---|
| D1 | Two-way decisions compare each side with a stored baseline for that side |
| O1 | rejected: newest file wins — clocks differ, and it cannot tell a new file from a deleted one |
| O2 | rejected: keeping the baseline on the drive — it would be lost or outdated when a drive is used elsewhere, and a copy on each side can disagree |
| C1 | Losing the local store means a new first match, which never deletes |

---

#### ADR-4 — Recognise a drive by marker and serial numbers

**Context.** The request asks for partition name and serial number.

**Decision.** Both are recorded and shown. The marker is added because it is the only identifier BackSync controls.

**Consequences.** The behaviour of the actual USB cases must be tested early.

| | Statement |
|---|---|
| D1 | A drive is recognised by a marker file together with the partition serial number; the hardware serial number supports the decision |
| O1 | rejected: partition name and serial number alone — the name is for people, and both survive a sector copy |
| O2 | rejected: hardware serial number alone — some USB cases may report none, or not a unique one |
| O3 | rejected: the Windows volume GUID alone — it is assigned by Windows, changes on formatting, and a volume can have several |
| C1 | A hidden folder is written to the root of every drive that is set up |
| C2 | A doubtful case becomes a question |

---

#### ADR-5 — Checkpoints as complete ordinary folders

**Context.** The user must be able to rely on the files even when the app is gone. The drives are exFAT and the folders hold a couple of GB (SRC-2).

**Decision.** Full copies. Hard links are an [NTFS feature](https://learn.microsoft.com/en-us/windows/win32/fileio/hard-links-and-junctions) (checked 2026-12-25), so they would not work on these drives.

**Consequences.** Twelve monthly checkpoints of 2 GB take 24 GB. If much larger folders are ever frozen, this decision needs another look.

| | Statement |
|---|---|
| D1 | A checkpoint is a dated folder with a real copy of every file |
| O1 | rejected: an archive or block store — smaller, but unreadable without BackSync |
| O2 | rejected: only the changed files — no checkpoint would be complete by itself |
| O3 | rejected: Windows shadow copies — tied to one disk and need administrator rights |
| O4 | rejected: hard links to unchanged files, the method of `rsync --link-dest` — exFAT has none, and for a couple of GB they save nothing worth the risk of one damaged file in every checkpoint |
| C1 | Each checkpoint needs the full space, which setup says |
| C2 | Damage to one checkpoint cannot reach another; files are marked read-only against edits by accident |

---

#### ADR-6 — SQLite for the local store

**Context.** Dependencies are avoided unless the alternative is prohibitively expensive.

**Evaluation.** *Complexity:* crash-safe storage is genuinely hard. *Stability:* maintained by Microsoft as part of .NET; SQLite itself is among the most widely used libraries. *Own dependencies:* the four SQLitePCLRaw packages, of which one holds the SQLite library itself; nothing else on .NET 10. *Use:* a small part. *Licence:* MIT for Microsoft.Data.Sqlite, Apache-2.0 for SQLitePCLRaw, public domain for SQLite; confirmed in the packages (Microsoft.Data.Sqlite 10.0.16, SQLitePCLRaw 2.1.14) on 26 December 2026. No known vulnerability was reported for them on that day.

**Pinning.** The project names the exact version, and `packages.lock.json` pins the packages it brings along.

| | Statement |
|---|---|
| D1 | The local store is a SQLite database, used through Microsoft.Data.Sqlite, the only third-party runtime dependency |
| O1 | rejected: JSON files — a baseline may hold hundreds of thousands of entries and must survive a power cut after every file |
| O2 | rejected: an own file format — transactions and recovery are hard to get right |
| C1 | The version is pinned in the project |

---

#### ADR-7 — A per-user app, not a Windows service

**Context.** One laptop, one user.

**Decision.** The simplest form that can reach the NAS with the user's own sign-in.

**Consequences.** Windows may warn about an unknown publisher at installation.

| | Statement |
|---|---|
| D1 | BackSync runs in the user's session, starts at sign-in and is installed for that user without administrator rights |
| O1 | rejected: a Windows service — it does not see the user's network sign-ins and mapped drives, and needs an administrator to install |
| O2 | rejected for the prototype: a signed MSIX package — it needs a certificate; to be reconsidered for a production version |
| C1 | Nothing is copied while nobody is signed in |

---

#### ADR-8 — Hold large changes

**Context.** A faithful copy also copies disasters.

**Decision.** Both limits must be reached.

**Consequences.** Now and then the user is asked about something intended, such as moving many files.

| | Statement |
|---|---|
| D1 | A run that would remove or replace at least 20 files and at least 25% of the known files waits for the user |
| O1 | rejected: a percentage alone — small folders would ask all the time |
| O2 | rejected: a number alone — large folders have busy days |
| C1 | The limits are assumptions and should be reviewed after some weeks of use |

---

#### ADR-9 — The program installs itself from a folder

**Context.** ADR-7 wants an installation for one user without administrator rights, and leaves the way open. MSIX is out for the prototype, because it needs a certificate.

**Decision.** The simplest thing that can be updated and removed cleanly: a folder that is copied by the program in it. No tool is added to the build.

**What a tool would bring.** One file to download instead of a folder, a compressed one, and code that has been tried on many computers. Their licences, looked up on 27 December 2026: Inno Setup has a licence of its own that allows any use; Velopack has the MIT License; WiX has the Microsoft Reciprocal License, and a maintenance fee for its finished downloads from users who earn money with it; NSIS has the zlib licence, with parts under the bzip2 and Common Public licences. None is GPL. Velopack would also be a package inside the app.

**Consequences.** None of these tools would remove the warning of Windows: that takes a signature. A signed MSIX package or the Microsoft Store stays the way for a production version, and is the developer's decision.

| | Statement |
|---|---|
| D1 | BackSync is handed over as one folder with .NET inside; BackSync.exe in it installs, updates and removes BackSync for the signed-in user |
| D2 | The program goes to `%LOCALAPPDATA%\Programs\BackSync`, and its data stays beside it in `%LOCALAPPDATA%\BackSync`, so that an update never replaces the data |
| O1 | rejected: an installer tool, such as Inno Setup, WiX, NSIS or Velopack — each is a dependency of the build, and what is hard here would still be ours to write: ending a run in good order, and respecting the switch in Windows |
| O2 | rejected: only a folder that the user copies — nothing would be in the list of installed apps, and an update by hand can replace half of the files |
| O3 | rejected: a single file — it unpacks its native parts to a temporary folder at the start, and hides from the user what is in it |
| O4 | rejected: a version without .NET inside — the user would install the .NET Desktop Runtime first, which needs an administrator |
| C1 | The program is not signed, so Windows can warn before its first start, and Smart App Control can refuse it |
| C2 | The folder takes about 180 MB, and security updates of .NET reach the user only with a new BackSync |

## Revision history

| Version | Date | Change |
|---|---|---|
| 0.4.34 | 2026-12-27 | New ADR-9: The program installs itself from a folder |
| 0.4.3 | 2026-12-26 | as built (#3): licences confirmed; Home shows the last success and the states of a damaged or unusable store |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
| 0.4.3 | 2026-12-26 | as built (#3): licences confirmed; Home shows the last success and the states of a damaged or unusable store |
| 0.3.0 | 2026-12-25 | SRC-2 answers: mapped NAS shares, USB off-site drive, exFAT, full-copy checkpoints (#32) |
| 0.2.0 | 2026-12-25 | Page created |
