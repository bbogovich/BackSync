---
id: ADR-8
title: Hold large changes
status: active
version: 0.2.0
rev: 0
page: ARCH.3
slot: decisions
order: 170
hash: bbc5f93ca7ca
---

D1: A run that would remove or replace at least 20 files and at least 25% of the known files waits for the user
O1: rejected: a percentage alone — small folders would ask all the time
O2: rejected: a number alone — large folders have busy days
C1: The limits are assumptions and should be reviewed after some weeks of use
