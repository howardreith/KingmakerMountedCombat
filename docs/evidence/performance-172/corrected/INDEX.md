# Corrected record of the 18 runs, 1 January 2027

The first record, [one folder up](../INDEX.md), stays as it was published at `4c93fa61`. This page replaces its list of long frames, its words on the mounted rides and the second stops, and the cases C02 to C05 and C18.
No run was repeated, replaced or left out, and nothing was played for this page.

## What was wrong

**The list of long frames used another clock than the summary.** The script that wrote it (`record_tables.py`, kept with the private evidence) took each frame's length from the column `delta_us`, which is Unity's `Time.unscaledDeltaTime`. The reader of the runs,
and so the summary, measures from the start of a frame to the start of the next on the recorder's stopwatch. Both were called "ms".

- **Proven:** in all 18 runs the first list holds exactly the frames whose Unity number is over 33.3 ms, and the summary's count is exactly the number of frames over 33.3 ms on the stopwatch. 2,143 frames were listed, 2,167 are over the limit; 280 of those listed are not over it, and 304 that are over it were missing.
  The counts disagreed in 15 runs, the longest frame by more than 0.05 ms in 16. In the other three runs the counts agree by chance, and the lists still hold different frames.
- **Excluded:** a shift by one frame (the two clocks agree best without one, within 0.4 to 0.5 ms on average), the last frame (both include it), changed files (every hash agrees), and rounding (the limits were compared before it).
- **Likely, not proven:** the clocks differ because Unity reads its time at the start of its loop and the recorder when the mod's update begins. What happens in between moves from one frame to its neighbour.

The first frame on which they part, in the first run (on foot A1): frame 6300 starts at 1,285,023,690 and ends at 1,285,357,272 ticks of a clock of ten million a second. That is 33.3582 ms and over the limit; Unity says 32.157 ms. The summary counted it, the list left it out. [The first such frame of every run](reconciliation.csv).

## What changes, and what does not

| | First record | Corrected |
|---|---|---|
| Frames over 33.3 ms in the list | 2,143 | **2,167** |
| Mounted, 33.3 to 50 ms, runs 1 to 3 without #172 | 9, 5, 14 | **13, 8, 14** |
| Mounted, 33.3 to 50 ms, runs 1 to 3 with #172 | 26, 41, 20 | **32, 41, 18** |
| "Most of them come in short bursts" | said of all | true of **one** run: in B2, 24 of 41 lie within two seconds. In the others at most 6 do |
| KMC update in those frames, without and with #172 | 0.96 to 1.48 and 0.84 to 0.98 ms | 1.14 to 1.44 and 0.84 to 0.98 ms |
| "The mod was not slower than usual in the collection frames" (C18) | said of the fight | wrong: 7 of the 33 collections without #172 began inside the KMC update, which then lasted over 0.2 s |
| New memory between two collections | 79 to 102 MB | 78 to 105 MB |
| Length of a frame with a collection | by Unity's clock | by the stopwatch; no median moves by more than 1.2 ms |

Unchanged: all medians, percentiles, rates a minute and longest frames of the summary, the heap figures, the KMC times, the number of collections and of second stops, and every frame over 100 ms. So the answer stays: less garbage and fewer collections, each as long as before. [All tables](TABLES.md).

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
- Beside the 93 collections without one: the stop of the collection itself is as long (226 and 229 ms). One difference is a lead, no more: 16 of the 24 followed a collection that began outside the measured parts, and 37 of the 93 did. It was found by looking, in few cases.

[Every collection from two frames before to five after it](around-collections.csv), with all measured parts, the heap and what the trace tells.

## The test itself is a good part of what was measured

- **44 of the 117 collections began inside the test's custody check**, two more in its trace, against 14 in the KMC update (all 14 without #172) and 4 in KMC's hooks. A collection begins at a request for memory, so this check, which opens its files in every frame, makes a good part of the garbage. How much is not measured. Play without the test
  has fewer collections than these windows, and the share of #172 in what remains may be larger.
- **Mounted, the check took longer with #172 in all three pairs:** +0.84, +0.26 and +0.30 ms a frame on average, while the KMC update took 0.47, 0.48 and 0.48 ms less. In B1 it was longer for the whole window. On foot the difference is −0.12, +0.09 and +0.19 ms, in the fight −0.08, −0.08 and +0.18, idle +0.21. Why is unknown; the check is the same code in both builds.
- **In the mounted frames from 33.3 to 50 ms it took 5.5 to 7.1 ms, against 3.1 to 3.9 ms elsewhere**, and the time outside all measured parts grew by 5 to 8 ms as well. So the longer mounted tail cannot be charged to #172, and #172 cannot be cleared of it either. The observer is one possible part of it.

Nothing was subtracted from any frame, and no check may be dropped for a better number.

## How to read the numbers

| Name | What it is |
|---|---|
| `ms` | (start of the next frame − start of this one) ÷ ticks a second × 1,000; for the last frame up to the closing row. Every digit is kept |
| `unity_ms` | Unity's own length of the same frame. Shown only; it decides nothing |
| over 33.3, 50, 100 | `ms` strictly greater, compared before rounding. A minute: count ÷ seconds of the window × 60 |
| `collection` | the count of collections rose between the two starts. **It marks the whole frame**, not the collection alone, whose own length was not recorded |
| `frames_since_collection`, `ms_since_collection` | from the last frame with a collection: how many frames, and the time from its end to the start of this one |
| second stop | over 100 ms, no collection in it, one to four frames after one |
| seconds between two | end of one frame with a collection to the end of the next, median |
| heap growth a frame | sum of all rises of the heap reading from one start to the next ÷ frames. **An estimate from below**: what a frame with a collection made is missing, and so is what was made in the 6 to 33 frames after one, in which the reading hardly rises |
| heap growth MB/s | rise from the first reading after a collection to the last before the next ÷ the seconds between them, median |
| heap just before a collection | the reading at the start of that frame. **An observation, not a fixed limit of the game** |
| KMC update | the mod's update without the test's own host inside it. The hooks, the rider's seat and pose stand apart (`riderSync`, `riderPose`, `hook…`) |
| `measured_ms`, `unmeasured_ms` | all measured parts, each without the measured parts inside it, and the recorder; and the rest of the frame. What the hooks of the recorder cost by themselves lies in the rest |
| A and B | the median of the three run values of a side. `…_mean` and `…_median` are taken within one run |

**The fight at equal headroom** is arithmetic, not a measurement. In the fight the heap stood at 438 MB before the collections without #172 and at 454 MB with it, in all three pairs; why is unknown. If collections came after the same 84.7 MB of growth, the slower growth (6.87 and not 7.47 MB/s) would put them 12.3 and not 11.3 s apart; observed were 14.8 s.
That assumes that the reading before a collection stands for the room there was, and that it does not depend on the build.

## The cases

- **C04, mounted walk:** every run had 7 units and the same buffs (one on the rider's mount, none on the others). The matcher does not compare these two, so this was checked here by hand. Untested: what the recorder does not time, and why there are more frames of 33.3 to 50 ms.
- **C05, fight:** 8 units and the same buffs in all six runs. Shown: the pair's held attack in real time, 16 or 17 strikes of the rider and 50 or 51 of the mount in each window. **Not tested: reactions, and the pair's defence against an enemy's attacks**, because the enemy never struck.
- C02 and C03 with [their corrected numbers](cases.csv).

## The evidence

[The identity and hashes of every run](sources.csv): frame file, request, game result, verdict, list of artifacts, receipt, DLL, MVID and plan. All files agree with the hash lists locked on 31 December. The readers at `eb775e89` judged the 18 runs and the two idle controls again and gave the same result as the first time, byte for byte.
For the six runs on foot the verdict of `kmtest` stays **unknown**, beside the pass that it recovered from the laptop; the other twelve are direct passes. All ran on OLD LAPTOP; mods and protected saves were restored after each.

To write these files again, judge each series with `scripts/runtime/Compare-CavalierFrames.ps1 -RunFolders … -Output <folder>/compare-foot` (`-mounted`, `-fight`, `-idle`), then run
`scripts/runtime/Write-FrameRecord.ps1 -EvidenceRoot <runs> -JudgedRoot <folder> -Published docs/evidence/performance-172 -Output <new folder>`. `scripts/Test-FrameRecord.ps1` needs no private evidence: it refuses series that do not fit, proves the rules on frames whose two clocks differ on purpose, and finds the contradictions of the first record and none in this one.
