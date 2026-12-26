---
id: TC-4
title: Names in other cases, and reparse points that are no links
verifies: [C8, C9]
---

Given "DOWNLOAD.TMP", "thumbs.DB" and a folder "download.tmp" with a file in it, at the top and in a subfolder, then none of them is in the listing, and none is reported as skipped.
Given names that only resemble a pattern, such as "a.tmpl" and "my desktop.ini", then they are listed.
Given folders and files that are reparse points but no links, then they are listed and copied like any other.
