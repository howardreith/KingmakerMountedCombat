# Corrected record of the 18 runs, 1 January 2027

The first record, [one folder up](../INDEX.md), stays as it was published at `4c93fa61`. This page replaces its list of long frames, its words on the mounted rides and the second stops, and the cases C02 to C05 and C18.
No run was repeated, replaced or left out, and nothing was played for this page.

## What was wrong

**The list of long frames used another clock than the summary.** The script that wrote it (`record_tables.py`, kept with the private evidence) took each frame's length from the column `delta_us`, which is Unity's `Time.unscaledDeltaTime`. The reader of the runs,
and so the summary, measures from the start of a frame to the start of the next on the recorder's stopwatch. Both were called "ms".

- **Proven:** in all 18 runs the first list holds exactly the frames whose Unity number is over 33.3 ms, and the summary's count is exactly the number of frames over 33.3 ms on the stopwatch. 2,143 frames were listed, 2,167 are over the limit; 280 of those listed are not over it, and 304 that are over it were missing.
  The counts disagreed in 15 runs, the longest frame by more than 0.05 ms in 16. In the other three runs the counts agree by chance, and the lists still hold different frames. Over 50 ms the counts disagreed in two runs (on foot A1: 14 in the summary and 13 in the list; A3: 10 and 9), over 100 ms in none.
- **Excluded:** a shift by one frame (the two clocks agree best without one, within 0.4 to 0.5 ms on average), the last frame (both include it), changed files (every hash agrees), and rounding (the limits were compared before it).
- **Likely, not proven:** the clocks differ because Unity reads its time at the start of its loop and the recorder when the mod's update begins. What happens in between moves from one frame to its neighbour.

The first frame on which they part, in the first run (on foot A1): frame 6300 starts at 1,285,023,690 and ends at 1,285,357,272 ticks of a clock of ten million a second. That is 33.3582 ms and over the limit; Unity says 32.157 ms. The summary counted it, the list left it out. [The first such frame of every run](reconciliation.csv).

## What changes, and what does not

| | First record | Corrected |
|---|---|---|
| Frames over 33.3 ms in the list | 2,143 | **2,167** |
| Mounted, 33.3 to 50 ms, runs 1 to 3 without #172 | 9, 5, 14 | **13, 8, 14** |
| Mounted, 33.3 to 50 ms, runs 1 to 3 with #172 | 26, 41, 20 | **32, 41, 18** |
| "Most of them come in short bursts" | said of all | depends on what a burst is. In B2, 24 of 41 lie within one stretch of two seconds; in every other mounted run at most 6 do. Counting every frame that belongs to some group of three within two seconds, it is 35 of 41 in B2, 17 of 32 in B1 and 3 to 7 in each of the other four |
| KMC update in those frames, medians of the three runs, without and with #172 | 0.96 to 1.48 and 0.84 to 0.98 ms | 1.14 to 1.44 and 0.84 to 0.98 ms |
| "The mod was not slower than usual in the collection frames" (C18) | said of the fight | wrong: in 7 of the 33 frames with a collection without #172, one part of the KMC update alone took more than 100 ms |
| Length of a whole frame with a collection, median of a run | by Unity's clock | by the stopwatch; no median moves by more than 1.2 ms |

The same within the rounding of the first summary: the medians, percentiles, rates a minute and longest frames, the heap readings and their growth between collections (run medians 79 to 101 MB), the KMC times, and the number of collections and of second stops. Beyond that rounding, three kinds of numbers move: the seconds between two collections in ten runs, by at most 0.003 s;
the growth in MB/s in two (fight A1 and B1), by 0.0005; and the run median of the length of a frame with a collection in all 18, by at most 1.2 ms, because of the other clock (one such frame by itself by up to 2.4 ms). A last digit can also differ by one where the first page rounded a number that was rounded already: fight A3 read 7.36 there and reads 7.35 here, from 7.355 and 7.354974. The 141 frames over 100 ms are the same frames, now with their stopwatch lengths.
So the answer stays: less heap growth and fewer collections, and the frames that hold one are as long as before.
[All tables, and the numbers of the first summary against the corrected ones](TABLES.md); the few that the corrected summary does not have are named there.

## Frames over 33.3 ms and the longest frame, run by run

| | A1 | B1 | A2 | B2 | A3 | B3 |
|---|---|---|---|---|---|---|
| On foot, frames over 33.3 ms: first list, corrected | 257, **267** | 16, **21** | 16, **17** | 14, **15** | 33, **33** | 11, **15** |
| Mounted | 17, **21** | 30, **36** | 13, **16** | 45, **45** | 20, **20** | 26, **24** |
| Fight | 280, **269** | 266, **263** | 284, **288** | 229, **233** | 340, **339** | 246, **245** |
| On foot, longest in ms: first list, corrected | 274.7, **275.9** | 236.4, **235.6** | 447.8, **448.8** | 463.0, **463.2** | 448.3, **448.3** | 227.4, **226.1** |
| Mounted | 424.7, **426.1** | 249.1, **249.2** | 468.5, **469.6** | 235.2, **234.1** | 321.4, **322.8** | 215.2, **215.1** |
| Fight | 422.2, **422.7** | 397.9, **399.0** | 396.9, **396.6** | 462.1, **463.8** | 467.9, **467.4** | 456.2, **456.2** |

## The second stop: still not explained

Of the 141 frames over 100 ms, 117 hold a collection. The other 24 come after one: 19 two frames later, 5 three frames later. They last 323 to 470 ms, 16 of them without #172 (after 68 collections) and 8 with it (after 49).

- **Where the time goes is unknown.** All measured parts together take 2.5 to 4.0 ms of each; the KMC update 0.27 to 0.75 ms. About 99 % lies outside everything the recorder measures. That may be the game, Unity, the drawing, the driver or the computer: nothing recorded tells them apart.
- In those frames the heap reading and the count of collections do not change, no order, strike or roll of the party begins, and the rider's distance from the mount is the usual one. They come on foot, mounted, in the fight and once in an idle control, so neither riding nor fighting is needed.
- Beside the 93 collections that no such stop followed: the **whole frame** with the collection is as long (medians 226 and 229 ms). How long the collections themselves were is not recorded.
- One lead was looked at and is weak. In the fight, 13 of the 15 collections before a second stop fell into frames in which no measured part held the long stop, against 22 of the 42 others. On foot the shares are the same (2 of 6, 8 of 24), and mounted they are nearly so (1 of 3, 7 of 27). It was found by looking, in few cases, and explains nothing.

[Every collection from two frames before to five after it](around-collections.csv), with every measured part, the heap reading and its change, and what the trace tells.

## The test itself stands in what was measured

- **In 44 of the 117 frames with a collection, the test's custody check alone took more than 100 ms**, in two more its trace, in 14 a part of the KMC update (all 14 without #172) and in 4 a KMC hook outside it. In 53 no measured part did. That tells in which part the time passed, not what started the collection: a part also stands still while a collection runs that something else started. The recorder reads the count of collections once a frame and records neither
  the request for memory nor the thread behind one. The check opens its files in every frame and so makes garbage of its own; whether it started any of the 44 is **not known**. How much memory it asks for, how many collections there would be without the test, and what share #172 would then have: not measured, and not to be inferred from here.
- **Mounted, the check took longer with #172 in all three pairs:** +0.84, +0.26 and +0.30 ms a frame on average, while the KMC update took 0.47, 0.48 and 0.48 ms less. In B1 both its mean and its median over the window were about 0.8 ms higher than in A1. On foot the difference is −0.12, +0.09 and +0.19 ms, in the fight −0.08, −0.08 and +0.18, idle +0.21. Why is unknown; the check is the same code in both builds.
- **In the mounted frames from 33.3 to 50 ms the median of the check was 5.5 to 7.1 ms in the six runs, against 3.1 to 3.9 ms in the shorter frames** ([every run](custody.csv); single checks there lie between about 2 and 14 ms), and the median time outside all measured parts was 5 to 8 ms longer as well. So the longer mounted tail cannot be charged to #172, and #172 cannot be cleared of it either. The observer is one possible part of it.

Nothing was subtracted from any frame, and no check may be dropped for a better number.

## How to read the numbers

| Name | What it is |
|---|---|
| `ms` | (start of the next frame − start of this one) ÷ ticks a second × 1,000; for the last frame up to the closing row. Every digit is kept |
| `unity_ms` | Unity's own length of the same frame. Shown only; it decides nothing |
| over 33.3, 50, 100 | `ms` strictly greater, compared before rounding. A minute: count ÷ seconds of the window × 60 |
| `collection` | the count of collections rose between the two starts. **It marks the whole frame**, not the collection alone, whose own length was not recorded. `collections` counts what the counter rose by, `collection_frames` the frames; here they are equal |
| `parts_over_100ms` | each measured part that took more than 100 ms of the frame by itself; no frame here has two. Where the time passed, not what started a collection |
| `frames_since_collection`, `ms_since_collection` | from the last frame with a collection: how many frames, and the time from its end to the start of this one |
| second stop | over 100 ms, no collection in it, one to four frames after one |
| seconds between two | end of one frame with a collection to the end of the next, median |
| heap growth a frame | sum of all rises of the heap reading from one start to the next ÷ frames. **An estimate from below**: what a frame with a collection made is missing. For 6 to 33 frames after one the reading rises by less than 16 KB a frame; these small rises are counted, and whether more was made than the reading shows is not known |
| heap growth MB/s | rise from the first reading after a collection to the reading at the start of the next frame with one ÷ the seconds from the end of the first such frame to the end of the next, so the time of that next frame is in it; median |
| heap just before a collection | the reading at the start of that frame. **An observation, not a fixed limit of the game** |
| KMC update | the mod's update without the test's own host inside it. The hooks, the rider's seat and pose stand apart (`riderSync`, `riderPose`, `hook…`) |
| `measured_ms`, `unmeasured_ms` | all measured parts, each without the measured parts inside it, and the recorder; and the rest of the frame |
| the columns of single parts, `…_us` | each part **with** what it calls, so they overlap and cannot be added up: `hookMove` may hold nearly the same time as the `riderSync` inside it. The cost of a hook of the recorder falls partly to the measured method that called the hooked one, partly to the rest of the frame |
| A and B | the median of the three run values of a side. `…_mean` and `…_median` are taken within one run |

**The fight at equal headroom** is arithmetic, not a measurement. In the fight the heap stood at 438 MB before the collections without #172 and at 454 MB with it, in all three pairs; why is unknown. If collections came after the same 84.7 MB of growth, the slower growth (6.87 and not 7.47 MB/s) would put them 12.3 and not 11.3 s apart; observed were 14.8 s.
That assumes three things, and none was tested: that the reading before a collection stands for the room there was; that the room does not depend on the build; and that the two rates would stay as they are. They would not quite: each is growth over the whole time between two collections, with the stops in it, so it would move with the spacing.

## The cases

- **C04, mounted walk:** every run began its window with 7 units and the same **number** of buffs on each of the party (one on the rider's mount, none on the others). Which units and which buffs was not recorded, nor whether they stayed, and the matcher does not compare the numbers; they were compared here. Untested: what the recorder does not time, and why there are more frames of 33.3 to 50 ms.
- **C05, fight:** 8 units and the same numbers of buffs at the start of all six windows, with the same limits. Shown: the pair's held attack in real time, 16 or 17 strikes of the rider and 50 or 51 of the mount in each window. **Not tested: reactions, and the pair's defence against an enemy's attacks**, because the enemy never struck.
- C02 and C03 with [their corrected numbers](cases.csv).

## The evidence

[The identity and hashes of every run](sources.csv): frame file, request, game result, verdict, list of artifacts, receipt, DLL, MVID and plan. The generator takes a run only if all of these belong to each other and to its frames, with the same plan by name and text, the same units and buffs, and the 18 runs only if the launch log names exactly them under the same labels. It reads the first record only in the very words in which it was published. All files agree with the hash lists locked on 31 December. The readers at `eb775e89` judged the 18 runs and the two idle controls again and gave the same result as the first time, byte for byte.
For the six runs on foot the verdict of `kmtest` stays **unknown**, beside the pass that it recovered from the laptop; the other twelve are direct passes. All ran on OLD LAPTOP; mods and protected saves were restored after each.

To write these files again, use Windows PowerShell 5.1, a new one for every command, in the folder of the repository. First judge the four series, each with its run folders in the order of their launches, separated by commas (A1, B1, A2, B2, A3, B3; idle A1, B1; the names stand in [sources.csv](sources.csv)):

    powershell.exe -NoProfile -Command "& scripts/runtime/Compare-CavalierFrames.ps1 -RunFolders <A1>,<B1>,<A2>,<B2>,<A3>,<B3> -Output <judged>/compare-foot"

and likewise `compare-mounted`, `compare-fight` and `compare-idle`. Then

    powershell.exe -NoProfile -File scripts/runtime/Write-FrameRecord.ps1 -EvidenceRoot <folder of all runs> -JudgedRoot <judged> -Published docs/evidence/performance-172 -Output <new folder>

`scripts/Test-FrameRecord.ps1` needs no private evidence. It refuses series, launch logs and evidence that do not belong together, proves the rules on frames whose two clocks differ on purpose, finds the contradictions of the first record, writes [TABLES.md](TABLES.md) and [cases.csv](cases.csv) again from the other files here, compares them line by line, works out the counts and the groups again from the list of frames, and checks that a changed cell in a copy is found out. It also compares the numbers of the first table and of the run by run table above with those files, the percentiles that lie among the long frames, and every verdict with the first launch log. What it cannot check without the private frame files: the medians and means over **all** frames of a run and the percentiles below 33.3 ms, which stand in `runs.csv`.
