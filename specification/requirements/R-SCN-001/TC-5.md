---
id: TC-5
title: The user's own names, and a list that changes
verifies: [C3, C7, C10, C11]
---

Given "*.iso", then "a.ISO" and a folder "old.iso" with its files are left out at every level, and "a.iso.txt" is not.
Given "*", "*.*", "*e*", "Videos/*.iso" and "a:b", then each is refused.
Given a backup and a name that is left out from now on, then its copies stay, also when the original is deleted, and no large change is asked about.
Given two folders that are kept the same and such a name, then a file deleted on one side meanwhile comes back from the other when the name is removed from the list, and files that differ are asked about.
