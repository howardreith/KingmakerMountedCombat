# What #172 changed in the game: 18 measured runs

Nothing here is for merging as it is. This branch holds a measuring tool and this record. Two builds were compared that differ by #172 alone (less work while nothing changes, released in 0.3.8), each with the same recorder added:

| | Starting point | With the recorder | DLL SHA-256, built on OLD LAPTOP | MVID |
|---|---|---|---|---|
| **A**, without #172 | 0.3.7, `b543a9a6a87d17122fc932c863151dba22934719` | `56ebe8542affbc0827eedd3bf549086d467d4c80` | `30306fdcf66aacec50b68e8b1a572ef0b6799d9d4a0443a8781a4544d77cf919` | `b9398a89-6233-43e2-9ea0-14b45aa8ff27` |
| **B**, with #172 | its direct successor `b7e7052696f45aa133722322dc9a94d5fe618f5d` | `eb775e8903f15bdec6d1b02d27db8acbf516aca5` | `b20e8b7f07b4150d8c32f04947466025c4d6f279eee88a8b554491a12dd9dc24` | `1f5d40c9-7ac8-4296-a637-b07f834995d1` |

Both call themselves 0.3.7. Neither is a file that was ever published, so the numbers say what #172 does, not how the public 0.3.8 performs to the millisecond.

## The answer

- **Did the garbage fall? Yes, in every pair of runs.** From 115 to 86 KB a frame on foot, 120 to 89 mounted, 242 to 218 in the fight. That is everything the game process created, not the mod alone.
- **Did the mod get faster? Yes, in every pair.** From 1.04 to 0.53 ms a frame on foot, 1.18 to 0.70 mounted, 1.11 to 0.63 in the fight. Nearly all of it is the action bar. A typical frame lasts 25 to 30 ms here, so this alone is hardly visible: the median frame became 0.3 to 0.4 ms shorter.
- **Did the pauses change? They became rarer, not shorter.** Each collection still stops the game for about 0.22 s. On foot they came every 27.8 s and not every 20.4 s, in all three pairs and with the same heap limit in all six runs. Mounted the same, every 27.0 and not every 19.8 s,
  but one of the three pairs had five collections on each side. In the fight every 14.8 and not every 11.4 s, of which only about one second follows from the smaller garbage ([why](#the-heap-limit)).
- **One thing got worse:** mounted, there were more frames between 33 and 50 ms with #172: 26, 41 and 20 in the three runs, against 9, 5 and 14. [Not explained](#more-slightly-long-frames-when-mounted).
- **The stutter is not gone.** #172 lengthens the time between two stops. It removes none of them.

## How it was measured

- OLD LAPTOP (i7-1065G7, Iris Plus), 1280x720 in a borderless window at 60 Hz, frame cap 90, no vertical sync. Kingmaker 2.1.7b, mod loader 0.33.3.0. Mounted Combat was the only mod.
- Order A1 B1 A2 B2 A3 B3, a fresh game for each run, 30 s of warm-up, then one window of 120 s. 31 December 2026: on foot 15:18 to 16:50, mounted 20:09 to 21:39, fight 21:40 to 23:12, with no other job between the six of a series.
- **All 18 runs passed, none was repeated or replaced, and no long frame was taken out.** For the six on foot `kmtest` says `unknown`, because GitHub stored no evidence that afternoon; for each of them it recovered from the laptop: pass. The other twelve are a direct `pass`.
  Mods were put back and the protected saves unchanged after every run. [Each launch with its hashes](launch-log.csv).
- **On foot:** the party of two riders beside their animals and one more character walks up and down one straight of 24 m by the player's own ground order. 20 or 21 orders and about 2,340 to 2,370 m for the five together in each window; somebody is on the move in 99 % of it.
- **Mounted:** the same straight with one rider in the saddle of a Horse, 2,390 to 2,440 m together.
- **Fight:** one mounted pair strikes one enemy in real time by one held order: 16 or 17 strikes of the rider and 50 or 51 of the Horse in each window. No strike by the enemy was recorded, so reactions and defence were not exercised.
- The Cavalier class was registered and on ordinary offer; nine companions took turns in its check. No run opened a level-up.
- Time is measured from the start of a frame to the start of the next on one clock. The collection count is read in every frame, so all frames have a known state.

[All numbers of each run](runs.csv) · [all 2,143 frames over 33.3 ms, with time, collection and the mod's share](long-frames.csv)

## On foot

Columns A and B hold the median of the three runs.

| | A1 | B1 | A2 | B2 | A3 | B3 | A | B |
|---|---|---|---|---|---|---|---|---|
| Median, ms | 25.77 | 25.49 | 25.63 | 25.30 | 25.62 | 25.33 | 25.63 | 25.33 |
| 95th percentile, ms | 34.45 | 28.71 | 28.76 | 28.67 | 29.02 | 28.46 | 29.02 | 28.67 |
| 99th percentile, ms | 43.88 | 31.71 | 31.08 | 31.61 | 32.48 | 30.87 | 32.48 | 31.61 |
| Longest, ms | 276 | 236 | 449 | 463 | 448 | 226 | 448 | 236 |
| Over 33.3 ms, a minute | 133.5 | 10.5 | 8.5 | 7.5 | 16.5 | 7.5 | 16.5 | 7.5 |
| Over 50 ms, a minute | 7.0 | 2.0 | 4.5 | 2.5 | 5.0 | 2.0 | 5.0 | 2.0 |
| Over 100 ms, a minute | 3.0 | 2.0 | 4.0 | 2.5 | 4.5 | 2.0 | 4.0 | 2.0 |
| Collections in the window | 6 | 4 | 6 | 4 | 6 | 4 | 6 | 4 |
| Seconds between two | 20.3 | 27.8 | 20.5 | 27.7 | 20.4 | 27.8 | 20.4 | 27.8 |
| Length of a collection frame, ms | 233 | 223 | 222 | 225 | 221 | 223 | 222 | 223 |
| Second stops (below) | 0 | 0 | 2 | 1 | 3 | 0 | 2 | 0 |
| New memory, KB a frame | 114 | 86 | 115 | 86 | 115 | 86 | 115 | 86 |
| Memory fills, MB/s | 4.34 | 3.20 | 4.34 | 3.18 | 4.34 | 3.19 | 4.34 | 3.19 |
| Heap limit, MB | 438 | 438 | 438 | 438 | 438 | 438 | 438 | 438 |
| Mod, mean µs a frame | 1,136 | 516 | 1,036 | 529 | 1,040 | 529 | 1,040 | 529 |
| Mod, median µs a frame | 981 | 497 | 956 | 508 | 956 | 509 | 956 | 508 |

A1 has a slow stretch in its last 30 s (133 frames a minute over 33.3 ms, seven of 50 to 65 ms). Its cause is unknown and it is kept. Without looking at it, A2 and A3 alone show the same difference in garbage, time and collections, but nearly none in the 99th percentile.

## Mounted

| | A1 | B1 | A2 | B2 | A3 | B3 | A | B |
|---|---|---|---|---|---|---|---|---|
| Median, ms | 25.80 | 25.83 | 25.76 | 25.50 | 25.74 | 25.44 | 25.76 | 25.50 |
| 95th percentile, ms | 28.84 | 29.84 | 28.80 | 29.20 | 28.98 | 28.91 | 28.84 | 29.20 |
| 99th percentile, ms | 31.46 | 32.72 | 30.95 | 32.94 | 31.46 | 31.70 | 31.46 | 32.72 |
| Longest, ms | 426 | 249 | 470 | 234 | 323 | 215 | 426 | 234 |
| Over 33.3 ms, a minute | 10.5 | 18.0 | 8.0 | 22.5 | 10.0 | 12.0 | 10.0 | 18.0 |
| Over 50 ms, a minute | 4.0 | 2.0 | 4.0 | 2.0 | 3.0 | 3.0 | 4.0 | 2.0 |
| Over 100 ms, a minute | 3.5 | 2.0 | 3.5 | 2.0 | 3.0 | 2.5 | 3.5 | 2.0 |
| Collections in the window | 6 | 4 | 6 | 4 | 5 | 5 | 6 | 4 |
| Seconds between two | 19.8 | 27.0 | 19.7 | 27.0 | 22.5 | 24.9 | 19.8 | 27.0 |
| Length of a collection frame, ms | 226 | 227 | 222 | 219 | 223 | 212 | 223 | 219 |
| Second stops (below) | 1 | 0 | 1 | 0 | 1 | 0 | 1 | 0 |
| New memory, KB a frame | 120 | 89 | 120 | 89 | 122 | 84 | 120 | 89 |
| Memory fills, MB/s | 4.41 | 3.26 | 4.42 | 3.25 | 4.44 | 3.17 | 4.42 | 3.25 |
| Heap limit, MB | 438 | 438 | 438 | 438 | 454 | 430 | 438 | 438 |
| Mod, mean µs a frame | 1,187 | 719 | 1,166 | 690 | 1,181 | 700 | 1,181 | 700 |
| Mod, median µs a frame | 1,112 | 710 | 1,088 | 662 | 1,094 | 676 | 1,094 | 676 |

### More slightly long frames when mounted

Frames between 33.3 and 50 ms in the whole window: 9, 5 and 14 without #172, and 26, 41 and 20 with it. The 95th and 99th percentile are a little higher too. Most of them come in short bursts. In these frames the mod takes less time with #172 (0.84 to 0.98 ms) than without (0.96 to 1.48 ms), and the run's own safety check takes
nearly twice its usual time on both sides. That speaks for the computer and not for the mod, but it is no proof, and on foot and in the fight it did not happen. Three more pairs would show whether it comes back.

## Fight in real time

| | A1 | B1 | A2 | B2 | A3 | B3 | A | B |
|---|---|---|---|---|---|---|---|---|
| Median, ms | 30.37 | 30.18 | 30.45 | 30.08 | 30.56 | 30.08 | 30.45 | 30.08 |
| 95th percentile, ms | 33.84 | 33.90 | 33.96 | 33.64 | 34.28 | 33.68 | 33.96 | 33.68 |
| 99th percentile, ms | 37.20 | 37.36 | 37.48 | 36.78 | 38.87 | 36.97 | 37.48 | 36.97 |
| Longest, ms | 423 | 399 | 397 | 464 | 467 | 456 | 423 | 456 |
| Over 33.3 ms, a minute | 134.5 | 131.5 | 144.0 | 116.5 | 169.5 | 122.5 | 144.0 | 122.5 |
| Over 50 ms, a minute | 6.5 | 5.0 | 7.5 | 6.5 | 8.0 | 5.5 | 7.5 | 5.5 |
| Over 100 ms, a minute | 6.5 | 5.0 | 7.0 | 5.5 | 7.0 | 5.0 | 7.0 | 5.0 |
| Collections in the window | 11 | 8 | 11 | 8 | 11 | 8 | 11 | 8 |
| Seconds between two | 11.2 | 14.8 | 11.4 | 14.8 | 11.4 | 14.8 | 11.4 | 14.8 |
| Length of a collection frame, ms | 230 | 230 | 233 | 232 | 229 | 231 | 230 | 231 |
| Second stops (below) | 2 | 2 | 3 | 3 | 3 | 2 | 3 | 2 |
| New memory, KB a frame | 242 | 218 | 243 | 218 | 242 | 219 | 242 | 218 |
| Memory fills, MB/s | 7.48 | 6.86 | 7.47 | 6.92 | 7.36 | 6.87 | 7.47 | 6.87 |
| Heap limit, MB | 438 | 454 | 438 | 454 | 438 | 454 | 438 | 454 |
| Mod, mean µs a frame | 1,195 | 640 | 1,105 | 631 | 1,106 | 634 | 1,106 | 634 |
| Mod, median µs a frame | 920 | 582 | 878 | 576 | 884 | 579 | 884 | 579 |

## The heap limit

A collection comes when the heap reaches a limit that the game's runtime sets itself and raises in steps. How often that happens depends on two things: how fast memory fills, which #172 changes, and how high the limit happens to be.

- **On foot** the limit was 438 MB in all six runs. Memory fills 26 % slower with #172 and the time between collections follows exactly.
- **Mounted** it was 438 MB in the first two pairs, with the same result. In the third pair A had 454 MB and B 430 MB. That explains why both had five collections there: memory still filled 29 % slower in B.
- **In the fight** it was 438 MB in all three runs of A and 454 MB in all three of B. Memory fills only 8 % slower. At the limit of A, the time between collections would go from about 11.3 to 12.3 s, not to 14.8 s. Whether #172 has anything to do with the higher limit is not known.

## The second stop

Two or three frames after some collections comes another stop of 0.32 to 0.47 s: after 16 of 68 collections in A and 8 of 49 in B. It makes the longest frame of most runs, so the rows "Longest" above compare luck, not builds. In these frames the mod's whole update takes its usual time or less. What the game does there is unknown.

## What the numbers contain

- **The run watches itself.** Its safety checks take 3.2 to 4.3 ms in every frame and may create part of the garbage; the recorder 0.02 ms, its trace 0.02 to 0.07 ms. They are in both builds and were not subtracted. Real play without them is faster than these frames.
- One run each of a party that stands idle, only to see this share: A median 28.9 ms, 10 collections, 245 KB a frame; B 28.7 ms, 8 collections, 224 KB. That is no comparison of the builds.
- "Mod" is the mod's update without the run's own steps. Its mean holds the collections that happened to fall into it, its median does not. The movement and animation hooks are listed apart in `runs.csv`: the animation hook falls from 18 to 3 µs on foot, the engagement hook from 27 to 15 µs in the fight.

Where the mod's time goes, in µs a frame (median of the three run medians, A to B):

| Part | On foot | Mounted | Fight |
|---|---|---|---|
| Action bar | 539 to 105 | 545 to 137 | 394 to 108 |
| Companions, of which the feat lists | 286 to 283, 210 to 208 | 278 to 284, 203 to 206 | 216 to 218, 160 to 163 |
| Shield | 13 to 5 | 77 to 61 | 69 to 55 |
| Pair updates | 10 to 9 | 66 to 68 | 98 to 99 |
| Cavalier | 31 to 32 | 32 to 33 | 24 to 26 |
| Saves, quiet | 13 to 13 | 15 to 15 | 12 to 12 |

After #172 the feat lists are the largest part left. They are handled in a change of their own, which is in neither build here. No full read of the game's library by the Cavalier check occurred in any run.

## Not shown

- **The reported stutter with the full set of mods.** Regular stops came back in both builds, every 11 to 28 s. Nothing here says how they look beside Call of the Wild, Tabletop and the others, or whether they were the ones reported.
- Parties with many buffs, two mounted pairs, fights with reactions, charges, turn-based fights, interactions, level-ups and the length of a save. [Each open case and its next step](cases.csv).
- How much of the garbage is the game's own, and how much, if any, comes from the safety checks.

## Checks and review of the tool

- On DATA, without a game, both builds: `Test-PlanFrames` 211 of 211, `Test-CavalierPlan` 5,913 of 5,913, `Test-TierSelection` 30 of 30, `Test-Harness` 293 of 293; `Validate-Source` 163 of 163. One earlier run of `Test-Harness` failed in 33 checks because another session's game was running on the PC.
- Six independent read-only reviews before the series. The last has no finding that must be fixed. **One small gap is left:** the reader checks the numbers of the walk orders but not who carried them out. An honest run is not affected.
- Trials before the series: one on an older state of the tool showed 49 collections that the tool's own safety check had caused. That was repaired before anything was compared, and its numbers are not used. One more trial of each of the three passed on the final state of B.

## This branch and main

Merging main into it conflicts in five files: `scripts/Test-CavalierPlan.ps1`, `scripts/runtime/CavalierPlan.ps1`, `scripts/runtime/cavalier-plans/manifest.json`, `scripts/workflow-impact-map.json` and `RuntimeAutomationHost.CavalierPlanSteps.cs`. They are left alone, because a merge would change the measured build. To keep the recorder for later
comparisons, it has to be carried over to main as a change of its own, with a review and a trial run.
