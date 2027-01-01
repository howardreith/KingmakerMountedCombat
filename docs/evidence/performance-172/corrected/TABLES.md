# Tables of the corrected record

Written by `scripts/runtime/Write-FrameRecord.ps1` from the other files of this folder; not edited by hand. Every length of a frame is stopwatch start to stopwatch start. A and B hold the median of the three runs of a side.

## On foot

| | A1 | B1 | A2 | B2 | A3 | B3 | A | B |
|---|---|---|---|---|---|---|---|---|
| Median frame, ms | 25.77 | 25.49 | 25.63 | 25.30 | 25.62 | 25.33 | 25.63 | 25.33 |
| 95th percentile, ms | 34.45 | 28.71 | 28.76 | 28.67 | 29.02 | 28.46 | 29.02 | 28.67 |
| 99th percentile, ms | 43.88 | 31.71 | 31.08 | 31.61 | 32.48 | 30.87 | 32.48 | 31.61 |
| Longest, ms | 275.9 | 235.6 | 448.8 | 463.2 | 448.3 | 226.1 | 448.3 | 235.6 |
| Frames over 33.3 ms | 267 | 21 | 17 | 15 | 33 | 15 | 33 | 15 |
| Frames from 33.3 to 50 ms | 253 | 17 | 8 | 10 | 23 | 11 | 23 | 11 |
| Frames over 50 ms | 14 | 4 | 9 | 5 | 10 | 4 | 10 | 4 |
| Frames over 100 ms | 6 | 4 | 8 | 5 | 9 | 4 | 8 | 4 |
| of these, with a collection | 6 | 4 | 6 | 4 | 6 | 4 | 6 | 4 |
| Second stops | 0 | 0 | 2 | 1 | 3 | 0 | 2 | 0 |
| Over 33.3 ms, a minute | 133.5 | 10.5 | 8.5 | 7.5 | 16.5 | 7.5 | 16.5 | 7.5 |
| Over 50 ms, a minute | 7.0 | 2.0 | 4.5 | 2.5 | 5.0 | 2.0 | 5.0 | 2.0 |
| Collections counted | 6 | 4 | 6 | 4 | 6 | 4 | 6 | 4 |
| Frames with a collection | 6 | 4 | 6 | 4 | 6 | 4 | 6 | 4 |
| Seconds between two, median | 20.3 | 27.8 | 20.5 | 27.7 | 20.4 | 27.8 | 20.4 | 27.8 |
| Length of a whole frame with a collection, median ms | 233 | 223 | 221 | 224 | 221 | 223 | 221 | 223 |
| Heap growth seen between frames, mean KB a frame (estimate) | 114 | 86 | 115 | 86 | 115 | 86 | 115 | 86 |
| Heap growth between collections, median MB/s (estimate) | 4.34 | 3.20 | 4.34 | 3.18 | 4.34 | 3.19 | 4.34 | 3.19 |
| Heap just before a collection, median MB | 438 | 438 | 438 | 438 | 438 | 438 | 438 | 438 |
| KMC update without the test host, mean microseconds | 1,136 | 516 | 1,036 | 529 | 1,040 | 529 | 1,040 | 529 |
| KMC update without the test host, median microseconds | 981 | 497 | 956 | 508 | 956 | 509 | 956 | 508 |
| Custody check of the test, mean microseconds | 3,581 | 3,458 | 3,362 | 3,457 | 3,305 | 3,492 | 3,362 | 3,458 |
| Custody check of the test, median microseconds | 3,175 | 3,264 | 3,109 | 3,310 | 3,128 | 3,316 | 3,128 | 3,310 |

## Mounted

| | A1 | B1 | A2 | B2 | A3 | B3 | A | B |
|---|---|---|---|---|---|---|---|---|
| Median frame, ms | 25.80 | 25.83 | 25.76 | 25.50 | 25.74 | 25.44 | 25.76 | 25.50 |
| 95th percentile, ms | 28.84 | 29.84 | 28.80 | 29.20 | 28.98 | 28.91 | 28.84 | 29.20 |
| 99th percentile, ms | 31.46 | 32.72 | 30.95 | 32.94 | 31.46 | 31.70 | 31.46 | 32.72 |
| Longest, ms | 426.1 | 249.2 | 469.6 | 234.1 | 322.8 | 215.1 | 426.1 | 234.1 |
| Frames over 33.3 ms | 21 | 36 | 16 | 45 | 20 | 24 | 20 | 36 |
| Frames from 33.3 to 50 ms | 13 | 32 | 8 | 41 | 14 | 18 | 13 | 32 |
| Frames over 50 ms | 8 | 4 | 8 | 4 | 6 | 6 | 8 | 4 |
| Frames over 100 ms | 7 | 4 | 7 | 4 | 6 | 5 | 7 | 4 |
| of these, with a collection | 6 | 4 | 6 | 4 | 5 | 5 | 6 | 4 |
| Second stops | 1 | 0 | 1 | 0 | 1 | 0 | 1 | 0 |
| Over 33.3 ms, a minute | 10.5 | 18.0 | 8.0 | 22.5 | 10.0 | 12.0 | 10.0 | 18.0 |
| Over 50 ms, a minute | 4.0 | 2.0 | 4.0 | 2.0 | 3.0 | 3.0 | 4.0 | 2.0 |
| Collections counted | 6 | 4 | 6 | 4 | 5 | 5 | 6 | 4 |
| Frames with a collection | 6 | 4 | 6 | 4 | 5 | 5 | 6 | 4 |
| Seconds between two, median | 19.8 | 27.0 | 19.7 | 27.0 | 22.5 | 24.9 | 19.8 | 27.0 |
| Length of a whole frame with a collection, median ms | 226 | 227 | 222 | 219 | 223 | 212 | 223 | 219 |
| Heap growth seen between frames, mean KB a frame (estimate) | 120 | 89 | 120 | 89 | 122 | 84 | 120 | 89 |
| Heap growth between collections, median MB/s (estimate) | 4.41 | 3.26 | 4.42 | 3.25 | 4.44 | 3.17 | 4.42 | 3.25 |
| Heap just before a collection, median MB | 438 | 438 | 438 | 438 | 454 | 430 | 438 | 438 |
| KMC update without the test host, mean microseconds | 1,187 | 719 | 1,166 | 690 | 1,181 | 700 | 1,181 | 700 |
| KMC update without the test host, median microseconds | 1,112 | 710 | 1,088 | 662 | 1,094 | 676 | 1,094 | 676 |
| Custody check of the test, mean microseconds | 3,246 | 4,089 | 3,274 | 3,531 | 3,309 | 3,614 | 3,274 | 3,614 |
| Custody check of the test, median microseconds | 3,085 | 3,917 | 3,071 | 3,286 | 3,102 | 3,332 | 3,085 | 3,332 |

## Fight in real time

| | A1 | B1 | A2 | B2 | A3 | B3 | A | B |
|---|---|---|---|---|---|---|---|---|
| Median frame, ms | 30.37 | 30.18 | 30.45 | 30.08 | 30.56 | 30.08 | 30.45 | 30.08 |
| 95th percentile, ms | 33.84 | 33.90 | 33.96 | 33.64 | 34.28 | 33.68 | 33.96 | 33.68 |
| 99th percentile, ms | 37.20 | 37.36 | 37.48 | 36.78 | 38.87 | 36.97 | 37.48 | 36.97 |
| Longest, ms | 422.7 | 399.0 | 396.6 | 463.8 | 467.4 | 456.2 | 422.7 | 456.2 |
| Frames over 33.3 ms | 269 | 263 | 288 | 233 | 339 | 245 | 288 | 245 |
| Frames from 33.3 to 50 ms | 256 | 253 | 273 | 220 | 323 | 234 | 273 | 234 |
| Frames over 50 ms | 13 | 10 | 15 | 13 | 16 | 11 | 15 | 11 |
| Frames over 100 ms | 13 | 10 | 14 | 11 | 14 | 10 | 14 | 10 |
| of these, with a collection | 11 | 8 | 11 | 8 | 11 | 8 | 11 | 8 |
| Second stops | 2 | 2 | 3 | 3 | 3 | 2 | 3 | 2 |
| Over 33.3 ms, a minute | 134.5 | 131.5 | 144.0 | 116.5 | 169.5 | 122.5 | 144.0 | 122.5 |
| Over 50 ms, a minute | 6.5 | 5.0 | 7.5 | 6.5 | 8.0 | 5.5 | 7.5 | 5.5 |
| Collections counted | 11 | 8 | 11 | 8 | 11 | 8 | 11 | 8 |
| Frames with a collection | 11 | 8 | 11 | 8 | 11 | 8 | 11 | 8 |
| Seconds between two, median | 11.2 | 14.8 | 11.4 | 14.8 | 11.4 | 14.8 | 11.4 | 14.8 |
| Length of a whole frame with a collection, median ms | 231 | 231 | 233 | 231 | 229 | 231 | 231 | 231 |
| Heap growth seen between frames, mean KB a frame (estimate) | 242 | 218 | 243 | 218 | 242 | 219 | 242 | 218 |
| Heap growth between collections, median MB/s (estimate) | 7.48 | 6.86 | 7.47 | 6.92 | 7.35 | 6.87 | 7.47 | 6.87 |
| Heap just before a collection, median MB | 438 | 454 | 438 | 454 | 438 | 454 | 438 | 454 |
| KMC update without the test host, mean microseconds | 1,195 | 640 | 1,105 | 631 | 1,106 | 634 | 1,106 | 634 |
| KMC update without the test host, median microseconds | 920 | 582 | 878 | 576 | 884 | 579 | 884 | 579 |
| Custody check of the test, mean microseconds | 4,309 | 4,227 | 4,255 | 4,179 | 4,073 | 4,248 | 4,255 | 4,227 |
| Custody check of the test, median microseconds | 4,037 | 4,138 | 4,036 | 4,101 | 4,074 | 4,105 | 4,037 | 4,105 |

## Idle controls, one launch each

| | A1 | B1 |
|---|---|---|
| Median frame, ms | 28.86 | 28.67 |
| 95th percentile, ms | 31.95 | 32.18 |
| 99th percentile, ms | 34.53 | 35.54 |
| Longest, ms | 455.6 | 228.7 |
| Frames over 33.3 ms | 82 | 122 |
| Frames from 33.3 to 50 ms | 71 | 114 |
| Frames over 50 ms | 11 | 8 |
| Frames over 100 ms | 11 | 8 |
| of these, with a collection | 10 | 8 |
| Second stops | 1 | 0 |
| Over 33.3 ms, a minute | 41.0 | 61.0 |
| Over 50 ms, a minute | 5.5 | 4.0 |
| Collections counted | 10 | 8 |
| Frames with a collection | 10 | 8 |
| Seconds between two, median | 11.8 | 15.1 |
| Length of a whole frame with a collection, median ms | 222 | 224 |
| Heap growth seen between frames, mean KB a frame (estimate) | 244 | 224 |
| Heap growth between collections, median MB/s (estimate) | 8.07 | 7.47 |
| Heap just before a collection, median MB | 438 | 454 |
| KMC update without the test host, mean microseconds | 896 | 485 |
| KMC update without the test host, median microseconds | 855 | 435 |
| Custody check of the test, mean microseconds | 4,228 | 4,438 |
| Custody check of the test, median microseconds | 4,127 | 4,155 |

## Published and corrected count of frames over 33.3 ms

| Run | Meant by the summary | In the first list | Corrected | Listed, but not over | Over, but not listed | Longest: summary, first list, corrected (ms) |
|---|---|---|---|---|---|---|
| foot A1 | 267 | 257 | 267 | 13 | 23 | 275.862, 274.7, 275.8620 |
| foot B1 | 21 | 16 | 21 | 1 | 6 | 235.555, 236.4, 235.5546 |
| foot A2 | 17 | 16 | 17 | 1 | 2 | 448.820, 447.8, 448.8204 |
| foot B2 | 15 | 14 | 15 | 1 | 2 | 463.229, 463.0, 463.2291 |
| foot A3 | 33 | 33 | 33 | 4 | 4 | 448.301, 448.3, 448.3012 |
| foot B3 | 15 | 11 | 15 | 0 | 4 | 226.138, 227.4, 226.1385 |
| mounted A1 | 21 | 17 | 21 | 1 | 5 | 426.089, 424.7, 426.0888 |
| mounted B1 | 36 | 30 | 36 | 3 | 9 | 249.188, 249.1, 249.1876 |
| mounted A2 | 16 | 13 | 16 | 0 | 3 | 469.603, 468.5, 469.6034 |
| mounted B2 | 45 | 45 | 45 | 5 | 5 | 234.110, 235.2, 234.1100 |
| mounted A3 | 20 | 20 | 20 | 2 | 2 | 322.791, 321.4, 322.7907 |
| mounted B3 | 24 | 26 | 24 | 3 | 1 | 215.058, 215.2, 215.0578 |
| fight A1 | 269 | 280 | 269 | 45 | 34 | 422.735, 422.2, 422.7353 |
| fight B1 | 263 | 266 | 263 | 42 | 39 | 398.968, 397.9, 398.9682 |
| fight A2 | 288 | 284 | 288 | 44 | 48 | 396.620, 396.9, 396.6203 |
| fight B2 | 233 | 229 | 233 | 34 | 38 | 463.794, 462.1, 463.7944 |
| fight A3 | 339 | 340 | 339 | 44 | 43 | 467.414, 467.9, 467.4143 |
| fight B3 | 245 | 246 | 245 | 37 | 36 | 456.237, 456.2, 456.2366 |
| All | 2167 | 2143 | 2167 | 280 | 304 | |

## The other numbers of the first summary

Each against the corrected one. A difference is told only where it is more than the rounding of the first summary, half a step of the last digit that its column was given in.

| First summary | Corrected | Runs that differ | Greatest difference |
|---|---|---|---|
| `seconds_between` | `seconds_between_median` | 10 | 0.002630 |
| `fill_mb_per_s` | `heap_growth_mb_per_s_median` | 2 | 0.000515 |
| `collection_frames_ms` | `collection_frame_ms_median` | 18 | 1.117500 |

No run differs by more than that in: `seconds`, `frames`, `median_ms`, `p95_ms`, `p99_ms`, `longest_ms`, `over33_per_min`, `over50_per_min`, `over100_per_min`, `collections`, `heap_limit_mb`, `room_mb`, `garbage_kb_per_frame`, `stops_after_collection`, `mod_mean_us`, `mod_median_us`, `recorder_us`, `custody_us`, `trace_us`, `controls_mean_us`, `controls_median_us`, `shield_mean_us`, `shield_median_us`, `companions_mean_us`, `companions_median_us`, `cavalier_mean_us`, `cavalier_median_us`, `persistence_mean_us`, `persistence_median_us`, `pairs_mean_us`, `pairs_median_us`, `turn_mean_us`, `turn_median_us`, `observer_mean_us`, `observer_median_us`, `saddles_mean_us`, `saddles_median_us`, `riderSync_mean_us`, `riderSync_median_us`, `riderPose_mean_us`, `riderPose_median_us`, `hookMove_mean_us`, `hookMove_median_us`, `hookAnimation_mean_us`, `hookAnimation_median_us`, `hookPointer_mean_us`, `hookPointer_median_us`, `hookEngagement_mean_us`, `hookEngagement_median_us`, `feats_mean_us`, `feats_median_us`, `stockCheck_mean_us`, `stockCheck_median_us`.

Not in the corrected summary, and so not compared: `gc_known_frames`, `moved_m`, `moving_pct`, `orders_in_window`, `strikes_rider`, `strikes_mount`, `strikes_enemy`, `full_library_reads`.

## Around the collections of the 18 runs

Median of each frame, counted from the one with the collection; milliseconds.

| Frame | With a second stop: length | not measured | custody | KMC update | Without: length | not measured | custody | KMC update |
|---|---|---|---|---|---|---|---|---|
| -2 | 29.7 | 24.7 | 3.90 | 0.93 | 28.0 | 23.2 | 3.56 | 0.84 |
| -1 | 30.0 | 24.9 | 3.95 | 0.84 | 28.6 | 23.3 | 3.77 | 0.84 |
| 0 | 226.4 | 220.7 | 4.03 | 0.90 | 228.5 | 21.5 | 4.24 | 0.85 |
| 1 | 21.5 | 18.6 | 2.24 | 0.58 | 25.2 | 21.1 | 2.96 | 0.77 |
| 2 | 372.1 | 369.3 | 2.21 | 0.53 | 25.7 | 21.2 | 3.06 | 0.80 |
| 3 | 31.3 | 26.0 | 2.18 | 0.59 | 25.2 | 20.9 | 3.36 | 0.84 |
| 4 | 27.8 | 23.4 | 2.29 | 0.62 | 26.0 | 20.9 | 3.40 | 0.82 |
| 5 | 27.7 | 23.2 | 2.67 | 0.61 | 25.8 | 21.4 | 3.45 | 0.86 |

24 second stops after 117 frames with a collection: 19 two frames after it, 5 three frames after it.
24 of those frames were followed by one. In the stops: length 322.8 to 469.6 ms, all measured parts together 2.54 to 3.95 ms, KMC update 0.27 to 0.75 ms, heap change 0 to 0 KB.

## What held the long part of a frame with a collection

Frames with a collection by the measured part that took more than 100 ms of them by itself, without the measured parts that it called. This tells in which part the time passed, not what started the collection: a part also stands still while a collection runs that something else started.

| Series | Side | Such frames | custody check of the test | trace of the test | a part of the KMC update | a KMC hook outside the update | no measured part |
|---|---|---|---|---|---|---|---|
| foot | A | 18 | 9 | 1 | 4 | 1 | 3 |
| foot | B | 12 | 5 | 0 | 0 | 0 | 7 |
| mounted | A | 17 | 8 | 1 | 3 | 1 | 4 |
| mounted | B | 13 | 9 | 0 | 0 | 0 | 4 |
| fight | A | 33 | 9 | 0 | 7 | 2 | 15 |
| fight | B | 24 | 4 | 0 | 0 | 0 | 20 |
| idle | A | 10 | 1 | 0 | 0 | 0 | 9 |
| idle | B | 8 | 4 | 0 | 0 | 0 | 4 |

The same by whether a second stop followed, in the 18 runs:

| Series | Followed by a second stop | of these, no measured part held it | Not followed | of these, no measured part held it |
|---|---|---|---|---|
| foot | 6 | 2 | 24 | 8 |
| mounted | 3 | 1 | 27 | 7 |
| fight | 15 | 13 | 42 | 22 |

## The custody check in frames from 33.3 to 50 ms without a collection

Medians in milliseconds; the other frames are those up to 33.3 ms without a collection.

| Run | Such frames | custody there | custody elsewhere | KMC update there | KMC update elsewhere | not measured there | not measured elsewhere | most of them in any 2 s | in any group of three within 2 s |
|---|---|---|---|---|---|---|---|---|---|
| foot A1 | 253 | 5.47 | 3.15 | 1.48 | 0.97 | 30.1 | 21.4 | 50 | 247 |
| foot B1 | 17 | 5.77 | 3.26 | 0.54 | 0.50 | 27.7 | 21.5 | 4 | 7 |
| foot A2 | 8 | 4.88 | 3.11 | 1.00 | 0.96 | 29.0 | 21.4 | 3 | 3 |
| foot B2 | 10 | 7.41 | 3.31 | 0.71 | 0.51 | 27.3 | 21.3 | 4 | 4 |
| foot A3 | 23 | 6.60 | 3.13 | 1.15 | 0.96 | 26.6 | 21.3 | 12 | 12 |
| foot B3 | 11 | 6.34 | 3.31 | 0.69 | 0.51 | 27.6 | 21.3 | 5 | 5 |
| mounted A1 | 13 | 6.11 | 3.08 | 1.20 | 1.11 | 26.1 | 21.3 | 3 | 3 |
| mounted B1 | 32 | 5.54 | 3.91 | 0.86 | 0.71 | 27.6 | 20.9 | 6 | 17 |
| mounted A2 | 8 | 7.07 | 3.07 | 1.14 | 1.09 | 26.0 | 21.3 | 3 | 3 |
| mounted B2 | 41 | 5.56 | 3.28 | 0.98 | 0.66 | 29.4 | 21.3 | 24 | 35 |
| mounted A3 | 14 | 5.69 | 3.10 | 1.44 | 1.09 | 27.7 | 21.3 | 4 | 7 |
| mounted B3 | 18 | 6.25 | 3.33 | 0.84 | 0.68 | 27.2 | 21.1 | 4 | 4 |
| fight A1 | 256 | 4.38 | 4.03 | 1.20 | 0.91 | 28.5 | 25.0 | 17 | 255 |
| fight B1 | 253 | 4.64 | 4.12 | 0.72 | 0.58 | 28.9 | 25.1 | 14 | 252 |
| fight A2 | 273 | 4.42 | 4.02 | 1.19 | 0.87 | 28.4 | 25.1 | 18 | 272 |
| fight B2 | 220 | 4.56 | 4.09 | 0.71 | 0.57 | 28.8 | 25.0 | 23 | 217 |
| fight A3 | 323 | 4.44 | 4.06 | 1.16 | 0.87 | 28.6 | 25.1 | 19 | 323 |
| fight B3 | 234 | 4.67 | 4.09 | 0.70 | 0.58 | 28.9 | 25.0 | 27 | 230 |
| idle A1 | 71 | 5.30 | 4.12 | 1.12 | 0.85 | 27.8 | 23.6 | 8 | 49 |
| idle B1 | 114 | 5.27 | 4.15 | 0.54 | 0.43 | 28.9 | 23.8 | 38 | 94 |

After a frame with a collection, 6 to 33 frames pass before the heap reading first rises by 16 KB or more in one frame, the idle controls included; 0 of these frames came too close to the end of the window to tell. Smaller rises in between are counted. Whether more was made in those frames than the reading shows is not known.
