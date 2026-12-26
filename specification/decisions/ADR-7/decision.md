---
id: ADR-7
title: A per-user app, not a Windows service
status: active
version: 0.2.0
rev: 0
page: ARCH.3
slot: decisions
order: 160
hash: e48fdcfac2bd
---

D1: BackSync runs in the user's session, starts at sign-in and is installed for that user without administrator rights
O1: rejected: a Windows service — it does not see the user's network sign-ins and mapped drives, and needs an administrator to install
O2: rejected for the prototype: a signed MSIX package — it needs a certificate; to be reconsidered for a production version
C1: Nothing is copied while nobody is signed in
