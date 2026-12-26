---
id: ADR-1
title: WPF on .NET 10
status: active
version: 0.2.0
rev: 0
page: ARCH.3
slot: decisions
order: 100
hash: 79f8302fe5ae
---

D1: The app is a WPF application on .NET 10 (LTS), with the engine in a class library
O1: rejected: WinUI 3 — it has no notification-area icon of its own and needs the Windows App SDK as a further dependency
O2: rejected: .NET 11 — its support ends on the same day as that of .NET 10, 14 November 2028, so it offers no longer life
O3: rejected: a web interface in a desktop shell — another runtime for an app that must stay small in the background
C1: Windows Forms' NotifyIcon, part of the same SDK, provides the icon and its notifications
C2: The engine and its tests also build and run on macOS and Linux
