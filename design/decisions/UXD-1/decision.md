---
id: UXD-1
title: Three purposes instead of nine kinds of sync
status: active
version: 0.1.0
rev: 0
maturity: draft
order: 80
area: GEN
serves: [F-SET-1]
hash: f92c9c34dd7f
pins: [definition@0.4.2, design@0.3.19]
---

D1: the first question is "What do you want to do?" with three answers: keep two folders the same, keep a backup up to date, save a checkpoint
Y1: the nine scenarios of the request differ in place and timing, which the later steps ask anyway; only the purpose decides what happens to the user's files
A1: rejected: one entry per scenario — nine similar choices, most of them wrong for the user
A2: rejected: a technical table of options as in rsync — the user would have to know the consequences
