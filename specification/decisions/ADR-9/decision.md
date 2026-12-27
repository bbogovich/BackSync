---
id: ADR-9
title: The program installs itself from a folder
status: active
version: 0.4.34
rev: 0
page: ARCH.3
slot: decisions
order: 180
hash: 0ccde04d2d8a
---

D1: BackSync is handed over as one folder with .NET inside; BackSync.exe in it installs, updates and removes BackSync for the signed-in user
D2: The program goes to `%LOCALAPPDATA%\Programs\BackSync`, and its data stays beside it in `%LOCALAPPDATA%\BackSync`, so that an update never replaces the data
O1: rejected: an installer tool, such as Inno Setup, WiX, NSIS or Velopack — each is a dependency of the build, and what is hard here would still be ours to write: ending a run in good order, and respecting the switch in Windows
O2: rejected: only a folder that the user copies — nothing would be in the list of installed apps, and an update by hand can replace half of the files
O3: rejected: a single file — it unpacks its native parts to a temporary folder at the start, and hides from the user what is in it
O4: rejected: a version without .NET inside — the user would install the .NET Desktop Runtime first, which needs an administrator
C1: The program is not signed, so Windows can warn before its first start, and Smart App Control can refuse it
C2: The folder takes about 180 MB, and security updates of .NET reach the user only with a new BackSync
