---
id: ADR-4
title: Recognise a drive by marker and serial numbers
status: active
version: 0.2.0
rev: 0
page: ARCH.3
slot: decisions
order: 130
hash: 2f0dc297193d
---

D1: A drive is recognised by a marker file together with the partition serial number; the hardware serial number supports the decision
O1: rejected: partition name and serial number alone — the name is for people, and both survive a sector copy
O2: rejected: hardware serial number alone — some USB cases may report none, or not a unique one
O3: rejected: the Windows volume GUID alone — it is assigned by Windows, changes on formatting, and a volume can have several
C1: A hidden folder is written to the root of every drive that is set up
C2: A doubtful case becomes a question
