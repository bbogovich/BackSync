---
id: TC-1
title: Counting
verifies: [C2, C3, C4, C10]
---

Given 3 equal files with different dates, 2 only on the first side, 1 only on the second and 2 that differ, then the counts are 3, 2, 1 and 2, and only files of equal size with different times were read.
Given files on both sides and no answer, then nothing is changed; given files on one side only, then they are copied without a question.
Given a folder that could not be read on one side, then nothing in it is counted, copied or removed, and later runs do not take its files for deleted.
